using System.Security.Cryptography;
using System.Text.Json;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Remote;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace ChurchSlides.Remote;

/// <summary>
/// The <c>/api/app/</c> paths, for programs such as Sermon Prompter (REM-012 to REM-014; C11.4, <c>docs/APP-API.md</c>).
/// The App password opens only these and the phone's cookie only the others (decision 1). The state and the slides are
/// ready-made strings, so asking every second never touches the UI thread (decision 12).
/// </summary>
internal sealed class AppApi(IRemoteCommands commands, IRemotePictures pictures, string password)
{
    public const string Prefix = "/api/app/";

    // An empty state until the App publishes the first one, just after the start
    private volatile string state = StateJson(new RemoteAppState());
    private volatile string slides = SlidesJson(new RemoteAppSlides("", []));
    private string slidesRevision = "";

    /// <summary>Takes the latest state, and the slides when their revision is new. Calls must not overlap.</summary>
    public void Publish(RemoteAppState latest, RemoteOutline outline)
    {
        if (latest.Revision != slidesRevision)
        {
            slides = SlidesJson(new RemoteAppSlides(latest.Revision, outline.Items)); // before the state that announces it
            slidesRevision = latest.Revision;
        }

        state = StateJson(latest);
    }

    /// <summary>The only endpoints (REM-009). A wrong or missing password is a plain 401: no <c>WWW-Authenticate</c>, so no browser asks (decision 4).</summary>
    public Task Handle(HttpContext context)
    {
        var request = context.Request;
        if (!RemoteAccess.PasswordMatches(request.Headers.Authorization, password))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        var path = request.Path.Value![Prefix.Length..];
        if (HttpMethods.IsGet(request.Method) && path == "state")
            return Send(context, state);
        if (HttpMethods.IsGet(request.Method) && path == "slides")
            return Send(context, slides);
        if (HttpMethods.IsGet(request.Method) && path.Split('/') is ["slides", var item, var slide, "small.jpg" or "medium.jpg"] parts
            && Guid.TryParse(item, out var itemId) && Guid.TryParse(slide, out var slideId))
            return Picture(context, new Id<ServiceItem>(itemId), new Id<Slide>(slideId), medium: parts[3] == "medium.jpg");
        if (HttpMethods.IsPost(request.Method) && path == "next")
            return Move(context, commands.Next);
        if (HttpMethods.IsPost(request.Method) && path == "previous")
            return Move(context, commands.Previous);
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Runs the command and answers with the state after it (decision 10). The wait ends with an exception, so a 500, when the
    /// program leaves or the host stops: closing the app never waits for it.
    /// </summary>
    private async Task Move(HttpContext context, Action command)
    {
        command();
        using var cancel = LeftOrStopping(context);
        await commands.Settled().WaitAsync(cancel.Token).ConfigureAwait(false);
        await Send(context, state).ConfigureAwait(false);
    }

    /// <summary>One slide's JPEG (REM-014). Its ETag is a hash of the bytes, so an unchanged slide is a 304 (decision 18). The wait ends as a move's does.</summary>
    private async Task Picture(HttpContext context, Id<ServiceItem> item, Id<Slide> slide, bool medium)
    {
        using var cancel = LeftOrStopping(context);
        var response = context.Response;
        if (await pictures.GetAsync(item, slide, medium, cancel.Token).WaitAsync(cancel.Token).ConfigureAwait(false) is not { } jpeg)
        {
            response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var tag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA256.HashData(jpeg), 0, 16)}\"");
        response.GetTypedHeaders().ETag = tag;
        if (context.Request.GetTypedHeaders().IfNoneMatch.Any(known => known.Compare(tag, useStrongComparison: false)))
        {
            response.StatusCode = StatusCodes.Status304NotModified;
            return;
        }

        response.ContentType = "image/jpeg";
        response.ContentLength = jpeg.Length;
        await response.Body.WriteAsync(jpeg, cancel.Token).ConfigureAwait(false);
    }

    private static CancellationTokenSource LeftOrStopping(HttpContext context) => CancellationTokenSource.CreateLinkedTokenSource(
        context.RequestAborted, context.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);

    private static Task Send(HttpContext context, string json)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        return context.Response.WriteAsync(json);
    }

    private static string StateJson(RemoteAppState state) => JsonSerializer.Serialize(state, RemoteJson.Default.RemoteAppState);

    private static string SlidesJson(RemoteAppSlides slides) => JsonSerializer.Serialize(slides, RemoteJson.Default.RemoteAppSlides);
}
