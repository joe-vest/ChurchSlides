using System.Net.Sockets;
using System.Text.Json;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Remote;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChurchSlides.Remote;

/// <summary>
/// The phone remote's web server (ARCH 10, C8.1 decisions 10-13): Kestrel on every interface, one page, a state event
/// stream and four commands, and with an App password the paths for programs (<see cref="AppApi"/>, C11.4).
/// It never touches the session: <see cref="Publish"/> is called from the UI thread with a ready snapshot, and commands go
/// to <see cref="IRemoteCommands"/>. The token and the App password are fixed for the host's life; a new one means a new host.
/// </summary>
public sealed class RemoteHost : IAsyncDisposable
{
    /// <summary>At most this many phones keep an event stream open (C8.1 decision 10).</summary>
    public const int MaxStreams = 8;

    internal const string CookieName = "cs_remote";
    private const string Refused = "<!DOCTYPE html><meta name=viewport content=\"width=device-width\"><p style=\"font:20px sans-serif\">Scan the QR code on the church computer again.</p>";
    private static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(15);

    private readonly IRemoteCommands commands;
    private readonly string token;
    private readonly AppApi? appApi;
    private readonly int port;
    private readonly Action<IWebHostBuilder>? configure;
    private readonly Lock gate = new();
    private readonly List<EventMailbox> streams = [];
    private string? latestState;
    private string? latestOutline;
    private WebApplication? app;

    /// <param name="appPassword">Null or empty: programs have no access (REM-012).</param>
    public RemoteHost(IRemoteCommands commands, IRemotePictures pictures, string token, string? appPassword, int port)
        : this(commands, pictures, token, appPassword, port, null)
    {
    }

    /// <param name="configure">Tests put a TestServer in place of Kestrel here.</param>
    internal RemoteHost(IRemoteCommands commands, IRemotePictures pictures, string token, string? appPassword, int port, Action<IWebHostBuilder>? configure)
    {
        this.commands = commands;
        this.token = token;
        appApi = string.IsNullOrEmpty(appPassword) ? null : new AppApi(commands, pictures, appPassword);
        this.port = port;
        this.configure = configure;
    }

    /// <summary>The running host's services, for tests to reach their TestServer.</summary>
    internal IServiceProvider? Services => app?.Services;

    /// <summary>Starts listening. False when the port can't be had: another program has it or Windows reserved it (REM-002). Other failures throw.</summary>
    public async Task<bool> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.AddServerHeader = false;
            k.ListenAnyIP(port);
        });
        configure?.Invoke(builder.WebHost);
        var web = builder.Build();
        web.Use(Guard);
        web.Run(Handle);
        try
        {
            await web.StartAsync().ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException { InnerException: AddressInUseException } or SocketException { SocketErrorCode: SocketError.AccessDenied })
        {
            // Another program has the port, or Windows reserved it (Hyper-V's excluded ranges refuse with access denied)
            await web.DisposeAsync().ConfigureAwait(false);
            return false;
        }

        app = web;
        return true;
    }

    public async Task StopAsync()
    {
        if (app is not { } web)
            return;
        app = null;
        await web.StopAsync().ConfigureAwait(false);
        await web.DisposeAsync().ConfigureAwait(false);
    }

    public ValueTask DisposeAsync() => new(StopAsync());

    /// <summary>
    /// Sends the state to every phone, and to each phone that connects later (REM-007). The outline goes only when its
    /// JSON differs from the last one sent, since it is the large part (C8.1 decision 12). Programs ask for
    /// <paramref name="appState"/> and the outline themselves (C11.4 decision 12). Any thread.
    /// </summary>
    public void Publish(RemoteState state, RemoteOutline outline, RemoteAppState appState)
    {
        var stateJson = JsonSerializer.Serialize(state, RemoteJson.Default.RemoteState);
        var outlineJson = JsonSerializer.Serialize(outline, RemoteJson.Default.RemoteOutline);
        lock (gate)
        {
            appApi?.Publish(appState, outline);
            latestState = stateJson;
            var outlineChanged = outlineJson != latestOutline;
            latestOutline = outlineJson;
            foreach (var stream in streams)
            {
                stream.Post("state", stateJson);
                if (outlineChanged)
                    stream.Post("outline", outlineJson);
            }
        }
    }

    /// <summary>
    /// The address check, then for a program its password (C11.4 decision 1), for a phone the token (or its cookie) and the
    /// POST header, before anything else (C8.1 decision 10).
    /// </summary>
    private async Task Guard(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (context.Connection.RemoteIpAddress is not { } ip || !RemoteAccess.IsPrivate(ip))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (request.Path.Value?.StartsWith(AppApi.Prefix, StringComparison.Ordinal) == true)
        {
            if (appApi is null)
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else
                await Answer(context, appApi.Handle).ConfigureAwait(false);
            return;
        }

        if (HttpMethods.IsGet(request.Method) && request.Path == "/" && request.Query.TryGetValue("t", out var given))
        {
            if (RemoteAccess.TokenMatches(given.ToString(), token))
            {
                context.Response.Cookies.Append(CookieName, token, new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Strict,
                    MaxAge = TimeSpan.FromDays(400), // the longest a browser keeps a cookie
                    Path = "/",
                });
                context.Response.Redirect("/"); // the token leaves the address bar
                return;
            }
        }
        else if (RemoteAccess.TokenMatches(request.Cookies[CookieName], token))
        {
            if (HttpMethods.IsPost(request.Method) && request.Headers["X-ChurchSlides"] != "1")
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden; // another web page can't send commands
                return;
            }

            await Answer(context, next).ConfigureAwait(false);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(Refused).ConfigureAwait(false);
    }

    private static async Task Answer(HttpContext context, RequestDelegate handler)
    {
        try
        {
            await handler(context).ConfigureAwait(false);
        }
        catch (Exception) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError; // the host goes on answering (SAFE-006)
        }
    }

    /// <summary>The phone's only endpoints (REM-009, C8.1 decision 11). A command answers 204 even when it does nothing.</summary>
    private Task Handle(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        if (HttpMethods.IsGet(context.Request.Method))
        {
            return path switch
            {
                "/" => Page.Send(context, "index.html"),
                "/app.js" => Page.Send(context, "app.js"),
                "/app.css" => Page.Send(context, "app.css"),
                "/api/events" => Events(context),
                _ => NotFound(context),
            };
        }

        if (!HttpMethods.IsPost(context.Request.Method))
            return NotFound(context);
        if (path == "/api/goto")
            return GoTo(context);
        Action? command = path switch
        {
            "/api/next" => commands.Next,
            "/api/previous" => commands.Previous,
            "/api/screen/normal" => () => commands.SetScreen(ScreenState.Normal),
            "/api/screen/black" => () => commands.SetScreen(ScreenState.Black),
            "/api/screen/clear" => () => commands.SetScreen(ScreenState.Clear),
            "/api/screen/logo" => () => commands.SetScreen(ScreenState.Logo),
            _ => null,
        };
        if (command is null)
            return NotFound(context);
        command();
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return Task.CompletedTask;
    }

    /// <summary>A tapped slide card (REM-011): <c>{item, slide}</c> as GUID strings, else 400.</summary>
    private async Task GoTo(HttpContext context)
    {
        RemoteGoTo? body;
        try
        {
            body = await JsonSerializer.DeserializeAsync(context.Request.Body, RemoteJson.Default.RemoteGoTo, context.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            body = null;
        }

        if (body is not null && Guid.TryParse(body.Item, out var item) && Guid.TryParse(body.Slide, out var slide))
        {
            commands.GoToSlide(new Id<ServiceItem>(item), new Id<Slide>(slide));
            context.Response.StatusCode = StatusCodes.Status204NoContent;
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
    }

    private static Task NotFound(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }

    /// <summary>
    /// The event stream (REM-007): the latest state at once, then each newer one, and a comment every 15 s so the
    /// connection stays open. Ends when the phone leaves or the host stops.
    /// </summary>
    private async Task Events(HttpContext context)
    {
        var mailbox = new EventMailbox();
        lock (gate)
        {
            if (streams.Count >= MaxStreams)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            streams.Add(mailbox);
            if (latestState is { } state)
                mailbox.Post("state", state);
            if (latestOutline is { } outline)
                mailbox.Post("outline", outline);
        }

        var stopping = context.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, stopping);
        try
        {
            var response = context.Response;
            response.ContentType = "text/event-stream";
            response.Headers.CacheControl = "no-cache";
            await response.StartAsync(cancel.Token).ConfigureAwait(false);
            while (true)
            {
                foreach (var (kind, data) in mailbox.Take())
                    await response.WriteAsync($"event: {kind}\ndata: {data}\n\n", cancel.Token).ConfigureAwait(false);
                await response.Body.FlushAsync(cancel.Token).ConfigureAwait(false);
                if (!await mailbox.WaitAsync(KeepAlive, cancel.Token).ConfigureAwait(false))
                    await response.WriteAsync(": keep-alive\n\n", cancel.Token).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (e is OperationCanceledException or IOException)
        {
            // the phone left, or the host is stopping
        }
        finally
        {
            lock (gate)
                streams.Remove(mailbox);
        }
    }
}
