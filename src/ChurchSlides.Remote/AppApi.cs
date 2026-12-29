using System.Text.Json;
using ChurchSlides.Engine.Remote;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ChurchSlides.Remote;

/// <summary>
/// The <c>/api/app/</c> paths, for programs such as Sermon Prompter (REM-012, REM-013; C11.4, <c>docs/APP-API.md</c>).
/// The App password opens only these and the phone's cookie only the others (decision 1). Answers are ready-made strings,
/// so asking every second never touches the UI thread (decision 12).
/// </summary>
internal sealed class AppApi(IRemoteCommands commands, string password)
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
        var stopping = context.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, stopping);
        await commands.Settled().WaitAsync(cancel.Token).ConfigureAwait(false);
        await Send(context, state).ConfigureAwait(false);
    }

    private static Task Send(HttpContext context, string json)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        return context.Response.WriteAsync(json);
    }

    private static string StateJson(RemoteAppState state) => JsonSerializer.Serialize(state, RemoteJson.Default.RemoteAppState);

    private static string SlidesJson(RemoteAppSlides slides) => JsonSerializer.Serialize(slides, RemoteJson.Default.RemoteAppSlides);
}
