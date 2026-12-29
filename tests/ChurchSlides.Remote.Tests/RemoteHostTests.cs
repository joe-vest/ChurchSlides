using System.Net;
using System.Net.Sockets;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Remote;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchSlides.Remote.Tests;

/// <summary>The phone remote's host: access, commands and the event stream (C8.1 decisions 10-12).</summary>
public sealed class RemoteHostTests : IAsyncDisposable
{
    private const string Token = "secret-token_123";
    private readonly FakeCommands commands = new();
    private readonly FakePictures pictures = new();
    private readonly List<RemoteHost> hosts = [];

    /// <summary>Tests choose the caller's address with this header; without it they come from 192.168.1.50.</summary>
    private const string TestIp = "X-Test-Ip";

    private async Task<(RemoteHost Host, HttpClient Client)> Start(string token = Token, string? password = null)
    {
        var host = new RemoteHost(commands, pictures, token, password, 0, web => web.UseTestServer().ConfigureServices(s => s.AddSingleton<IStartupFilter, TestAddress>()));
        hosts.Add(host);
        Assert.True(await host.StartAsync());
        var server = (TestServer)host.Services!.GetRequiredService<IServer>();
        server.BaseAddress = new Uri("http://192.168.1.20:8088/");
        return (host, server.CreateClient());
    }

    private static readonly RemoteOutline NoEntries = new([]);

    private static HttpClient WithCookie(HttpClient client, string token = Token)
    {
        client.DefaultRequestHeaders.Add("Cookie", $"cs_remote={token}");
        return client;
    }

    private static HttpRequestMessage Post(string path, bool header = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (header)
            request.Headers.Add("X-ChurchSlides", "1");
        return request;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var host in hosts)
            await host.DisposeAsync();
    }

    // ---- REM-003: the token and the cookie ----

    [Fact]
    public async Task REM_003_token_sets_cookie_and_redirects()
    {
        var (_, client) = await Start();

        var response = await client.GetAsync($"/?t={Token}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location!.OriginalString);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith($"cs_remote={Token}", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=34560000", cookie, StringComparison.OrdinalIgnoreCase);

        var page = await WithCookie(client).GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("text/html", page.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task REM_003_no_cookie_is_401()
    {
        var (_, client) = await Start();

        foreach (var path in new[] { "/", "/app.js", "/api/events", $"/?t=wrong" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("Scan the QR code on the church computer again.", await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await WithCookie(client, "wrong").GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(Post("/api/next"))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Fact]
    public async Task REM_003_old_token_is_401_after_regenerate()
    {
        var (old, _) = await Start();
        await old.StopAsync();
        var (_, client) = await Start(RemoteAccess.NewToken());

        Assert.Equal(HttpStatusCode.Unauthorized, (await WithCookie(client).GetAsync("/")).StatusCode);
    }

    [Fact]
    public void REM_003_new_tokens_are_128_bits_of_base64url()
    {
        var a = RemoteAccess.NewToken();

        Assert.Equal(22, a.Length);
        Assert.Matches("^[A-Za-z0-9_-]+$", a);
        Assert.NotEqual(a, RemoteAccess.NewToken());
        Assert.True(RemoteAccess.TokenMatches(a, a));
        Assert.False(RemoteAccess.TokenMatches(null, a));
        Assert.False(RemoteAccess.TokenMatches(a[..^1], a));
    }

    // ---- REM-004: private addresses only ----

    [Fact]
    public async Task REM_004_public_address_is_refused()
    {
        var (_, client) = await Start();
        WithCookie(client);

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add(TestIp, "8.8.8.8");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(request)).StatusCode);

        var command = Post("/api/next");
        command.Headers.Add(TestIp, "2001:4860::8888");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(command)).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Theory]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("172.15.0.1", false)]
    [InlineData("192.168.1.50", true)]
    [InlineData("192.169.0.1", false)]
    [InlineData("169.254.10.10", true)]
    [InlineData("127.0.0.1", true)]
    [InlineData("::1", true)]
    [InlineData("fe80::1", true)]
    [InlineData("fd12:3456::1", true)]
    [InlineData("fc00::1", true)]
    [InlineData("2001:db8::1", false)]
    [InlineData("::ffff:192.168.1.5", true)]
    [InlineData("::ffff:8.8.8.8", false)]
    [InlineData("8.8.8.8", false)]
    public void REM_004_private_ranges(string address, bool isPrivate) =>
        Assert.Equal(isPrivate, RemoteAccess.IsPrivate(IPAddress.Parse(address)));

    // ---- REM-005: commands ----

    [Fact]
    public async Task REM_005_next_previous_and_screen_call_commands()
    {
        var (_, client) = await Start();
        WithCookie(client);

        foreach (var path in new[] { "/api/next", "/api/previous", "/api/screen/normal", "/api/screen/black", "/api/screen/clear", "/api/screen/logo" })
            Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(Post(path))).StatusCode);

        Assert.Equal(["Next", "Previous", "Screen Normal", "Screen Black", "Screen Clear", "Screen Logo"], commands.Calls);
    }

    [Fact]
    public async Task REM_005_unknown_screen_is_404()
    {
        var (_, client) = await Start();
        WithCookie(client);

        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(Post("/api/screen/toggle"))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    // ---- REM-009: nothing else ----

    [Fact]
    public async Task REM_009_post_without_header_is_refused()
    {
        var (_, client) = await Start();
        WithCookie(client);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(Post("/api/next", header: false))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Fact]
    public async Task REM_009_no_other_endpoints()
    {
        var (_, client) = await Start();
        WithCookie(client);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/app.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/app.css")).StatusCode);
        foreach (var path in new[] { "/index.html", "/api", "/api/state", "/api/goto", "/api/outline", "/settings.json", "/App.js" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(Post("/api/stop"))).StatusCode);
        Assert.NotEqual(HttpStatusCode.NoContent, (await client.GetAsync("/api/next")).StatusCode); // a GET never commands
        Assert.Equal(0, commands.Count);
    }

    // ---- REM-007: the event stream ----

    [Fact]
    public async Task REM_007_events_stream_sends_the_latest_state_on_connect_and_on_publish()
    {
        var (host, client) = await Start();
        WithCookie(client);
        host.Publish(new RemoteState { Open = true, Screen = "black" }, NoEntries, new RemoteAppState());

        using var response = await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType!.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());

        var first = await NextEvent(reader);
        Assert.Equal("state", first.Kind);
        Assert.Contains("\"screen\":\"black\"", first.Data);
        Assert.Equal(("outline", """{"items":[]}"""), await NextEvent(reader));

        var sent = DateTime.UtcNow;
        host.Publish(new RemoteState { Open = true, Presenting = true, Mode = "live" }, NoEntries, new RemoteAppState());
        var second = await NextEvent(reader);
        Assert.True(DateTime.UtcNow - sent < TimeSpan.FromMilliseconds(300), "state reached the phone late");
        Assert.Contains("\"presenting\":true", second.Data);
        Assert.Contains("\"mode\":\"live\"", second.Data);
    }

    [Fact]
    public async Task REM_007_ninth_stream_is_503()
    {
        var (_, client) = await Start();
        WithCookie(client);
        var open = new List<HttpResponseMessage>();
        for (var i = 0; i < RemoteHost.MaxStreams; i++)
        {
            var response = await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            open.Add(response);
        }

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead)).StatusCode);

        open[0].Dispose(); // a phone leaves: its place is free again
        await WaitUntil(async () => (await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead)).StatusCode == HttpStatusCode.OK);
        open.ForEach(r => r.Dispose());
    }

    [Fact]
    public void REM_007_slow_client_gets_only_the_latest_state()
    {
        var mailbox = new EventMailbox();

        mailbox.Post("state", "1");
        mailbox.Post("state", "2");
        mailbox.Post("state", "3");

        Assert.Equal([("state", "3")], mailbox.Take());
        Assert.Empty(mailbox.Take());
    }

    // ---- REM-011: the Slides screen ----

    private static HttpRequestMessage GoTo(string json)
    {
        var request = Post("/api/goto");
        request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        return request;
    }

    [Fact]
    public async Task REM_011_goto_calls_GoToSlide()
    {
        var (_, client) = await Start();
        WithCookie(client);
        var item = Guid.NewGuid();
        var slide = Guid.NewGuid();

        var response = await client.SendAsync(GoTo($$"""{"item":"{{item}}","slide":"{{slide}}"}"""));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([$"GoTo {item} {slide}"], commands.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{"item":"x","slide":"00000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"item":"00000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"item":1,"slide":2}""")]
    public async Task REM_011_goto_with_bad_ids_is_400(string body)
    {
        var (_, client) = await Start();
        WithCookie(client);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(GoTo(body))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Fact]
    public async Task REM_011_outline_sent_on_connect_and_only_when_changed()
    {
        var (host, client) = await Start();
        WithCookie(client);
        var a = new RemoteOutline([new RemoteEntry("i1", 1, "Amazing Grace", true, [new RemoteCard("s1", 1, "V1", "Amazing grace", false, null)])]);
        var b = new RemoteOutline([new RemoteEntry("i1", 1, "Amazing Grace", true, [new RemoteCard("s1", 1, "V1", "How sweet", false, null)])]);
        host.Publish(new RemoteState { Open = true }, a, new RemoteAppState());

        using var response = await client.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync());
        Assert.Equal("state", (await NextEvent(reader)).Kind);
        var outline = await NextEvent(reader);
        Assert.Equal("outline", outline.Kind);
        Assert.Contains("\"title\":\"Amazing Grace\"", outline.Data);
        Assert.Contains("\"choosable\":true", outline.Data);

        host.Publish(new RemoteState { Open = true, Screen = "black" }, a with { Items = [.. a.Items] }, new RemoteAppState()); // equal content: no outline
        Assert.Equal("state", (await NextEvent(reader)).Kind);
        host.Publish(new RemoteState { Open = true, Screen = "clear" }, b, new RemoteAppState());
        Assert.Equal("state", (await NextEvent(reader)).Kind);
        var changed = await NextEvent(reader);
        Assert.Equal("outline", changed.Kind);
        Assert.Contains("How sweet", changed.Data);
    }

    // ---- REM-012: programs and their password (C11.4 decisions 1 to 5) ----

    private const string Password = "church";
    private static readonly string[] AppPaths = ["/api/app/state", "/api/app/slides"];

    private static HttpClient WithPassword(HttpClient client, string password = Password)
    {
        client.DefaultRequestHeaders.Authorization = new("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(":" + password)));
        return client;
    }

    private static HttpRequestMessage AppPost(string path) => new(HttpMethod.Post, path);

    [Theory]
    [InlineData("church")]
    [InlineData("a")]
    [InlineData(" más allá: ✝ ")]
    public async Task REM_012_the_password_opens_the_app_paths(string password)
    {
        var (_, client) = await Start(password: password);
        WithPassword(client, password);

        foreach (var path in AppPaths)
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        }

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(AppPost("/api/app/next"))).StatusCode); // no X-ChurchSlides needed
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Basic")]
    [InlineData("Basic not-base64!")]
    [InlineData("Basic Y2h1cmNo")] // "church", with no colon
    [InlineData("Basic am9lOmNodXJjaA==")] // "joe:church": the user name is empty
    [InlineData("Basic OkNodXJjaA==")] // ":Church"
    [InlineData("Basic Og==")] // ":"
    [InlineData("Bearer OmNodXJjaA==")]
    public async Task REM_012_a_wrong_or_missing_password_is_401(string? header)
    {
        var (_, client) = await Start(password: Password);
        if (header is not null)
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", header);

        foreach (var path in new[] { "/api/app/state", "/api/app/slides", "/api/app/state?password=church", "/api/app/state?t=church", "/api/app/other" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Empty(response.Headers.WwwAuthenticate); // no browser asks for it
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(AppPost("/api/app/next"))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task REM_012_no_password_set_is_401(string? password)
    {
        var (_, client) = await Start(password: password);
        WithPassword(client, "");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/app/state")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(AppPost("/api/app/next"))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Fact]
    public async Task REM_012_cookie_and_password_open_only_their_own_paths()
    {
        var (host, phone) = await Start(password: Password);
        WithCookie(phone);
        foreach (var path in AppPaths)
            Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.SendAsync(Post("/api/app/next"))).StatusCode);

        var program = WithPassword(((TestServer)host.Services!.GetRequiredService<IServer>()).CreateClient());
        foreach (var path in new[] { "/", "/app.js", "/api/events", $"/?t={Password}" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await program.GetAsync(path)).StatusCode);
        foreach (var path in new[] { "/api/next", "/api/screen/black", "/api/goto" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await program.SendAsync(Post(path))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    [Fact]
    public async Task REM_012_a_public_address_is_refused_even_with_the_password()
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client).DefaultRequestHeaders.Add(TestIp, "8.8.8.8");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/app/state")).StatusCode);
    }

    // ---- REM-013: the state, the slides and the moves (C11.4 decisions 9 to 13) ----

    private static RemoteAppState At(int number, string revision = "r1") => new()
    {
        Open = true,
        Presenting = true,
        Mode = "live",
        Revision = revision,
        Current = new RemoteSlide("i1", $"s{number}", "Sermon", number, 9, $"Point {number}", "Text"),
    };

    [Theory]
    [InlineData("next", "Next")]
    [InlineData("previous", "Previous")]
    public async Task REM_013_a_move_answers_with_the_state_after_it(string path, string call)
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        host.Publish(new RemoteState(), NoEntries, At(4));
        var uiThread = new TaskCompletionSource();
        commands.Settling = () => uiThread.Task;

        var answer = client.SendAsync(AppPost($"/api/app/{path}"));
        await Task.Delay(50);
        Assert.False(answer.IsCompleted); // the slide hasn't moved yet
        host.Publish(new RemoteState(), NoEntries, At(5));
        uiThread.SetResult();

        var response = await answer;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"slide\":\"s5\"", body);
        Assert.Equal(body, await client.GetStringAsync("/api/app/state"));
        Assert.Equal([call], commands.Calls);
    }

    [Fact]
    public async Task REM_013_a_move_that_goes_nowhere_answers_the_same_slide()
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        host.Publish(new RemoteState(), NoEntries, At(9));
        var before = await client.GetStringAsync("/api/app/state");

        var response = await client.SendAsync(AppPost("/api/app/next"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(before, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task REM_013_state_leaves_out_what_has_no_value()
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        host.Publish(new RemoteState(), NoEntries, new RemoteAppState { Open = true, Revision = "r1" });

        Assert.Equal("""{"open":true,"presenting":false,"screen":"normal","revision":"r1"}""", await client.GetStringAsync("/api/app/state"));
    }

    [Fact]
    public async Task REM_013_slides_lists_every_entry_with_the_revision()
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        Assert.Contains("\"items\":[]", await client.GetStringAsync("/api/app/slides")); // asked before the first state

        var outline = new RemoteOutline([new RemoteEntry("i1", 1, "Sermon", true, [new RemoteCard("s1", 1, "Point 1", "Text", false, "#1A73E8")])]);
        host.Publish(new RemoteState(), outline, At(1));

        Assert.Equal(
            """{"revision":"r1","items":[{"item":"i1","number":1,"title":"Sermon","choosable":true,"slides":[{"slide":"s1","number":1,"title":"Point 1","text":"Text","skipped":false,"color":"#1A73E8"}]}]}""",
            await client.GetStringAsync("/api/app/slides"));

        host.Publish(new RemoteState(), NoEntries, At(1, "r2"));
        Assert.Equal("""{"revision":"r2","items":[]}""", await client.GetStringAsync("/api/app/slides"));
    }

    [Fact]
    public async Task REM_013_stopping_the_host_ends_a_waiting_move()
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        var asked = new TaskCompletionSource();
        commands.Settling = () =>
        {
            asked.SetResult();
            return new TaskCompletionSource().Task; // the UI thread is busy closing the app
        };
        var answer = client.SendAsync(AppPost("/api/app/next"));
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(HttpStatusCode.InternalServerError, (await answer.WaitAsync(TimeSpan.FromSeconds(5))).StatusCode);
    }

    // ---- REM-014: the pictures (C11.4 decisions 14 to 19) ----

    private static readonly Guid Item = Guid.NewGuid();
    private static readonly Guid SlideId = Guid.NewGuid();

    [Theory]
    [InlineData("small", false)]
    [InlineData("medium", true)]
    public async Task REM_014_a_picture_is_a_jpeg_with_an_etag_and_304_when_unchanged(string size, bool medium)
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client);
        var path = $"/api/app/slides/{Item}/{SlideId}/{size}.jpg";

        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(pictures.Jpeg, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal((Item, SlideId, medium), Assert.Single(pictures.Asked));

        client.DefaultRequestHeaders.IfNoneMatch.Add(response.Headers.ETag!);
        var same = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotModified, same.StatusCode);
        Assert.Equal(response.Headers.ETag, same.Headers.ETag);
        Assert.Empty(await same.Content.ReadAsByteArrayAsync());

        pictures.Jpeg = [4, 5];
        var changed = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.NotEqual(response.Headers.ETag, changed.Headers.ETag);
    }

    [Fact]
    public async Task REM_014_an_unknown_slide_or_size_is_404()
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client);

        foreach (var path in new[]
        {
            $"{Item}/{SlideId}/large.jpg", $"{Item}/{SlideId}/small.png", $"{Item}/{SlideId}/small.jpg/", $"{Item}/{SlideId}", $"{Item}/x/small.jpg", $"x/{SlideId}/small.jpg", "",
        })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/app/slides/" + path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(AppPost($"/api/app/slides/{Item}/{SlideId}/small.jpg"))).StatusCode);
        Assert.Empty(pictures.Asked);

        pictures.Jpeg = null; // no such slide in the Service
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/app/slides/{Item}/{SlideId}/small.jpg")).StatusCode);
    }

    [Fact]
    public async Task REM_014_SAFE_006_a_failed_picture_is_500_and_the_host_goes_on()
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client);
        pictures.Fails = true;

        Assert.Equal(HttpStatusCode.InternalServerError, (await client.GetAsync($"/api/app/slides/{Item}/{SlideId}/small.jpg")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/app/state")).StatusCode);
    }

    [Fact]
    public async Task REM_014_REM_012_pictures_need_the_password()
    {
        var (_, client) = await Start(password: Password);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/app/slides/{Item}/{SlideId}/small.jpg")).StatusCode);
        Assert.Empty(pictures.Asked);
    }

    [Fact]
    public async Task REM_014_stopping_the_host_ends_a_waiting_picture()
    {
        var (host, client) = await Start(password: Password);
        WithPassword(client);
        pictures.Waits = true;
        var answer = client.GetAsync($"/api/app/slides/{Item}/{SlideId}/small.jpg");
        await WaitUntil(() => Task.FromResult(pictures.Asked.Count == 1));

        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(HttpStatusCode.InternalServerError, (await answer.WaitAsync(TimeSpan.FromSeconds(5))).StatusCode);
    }

    [Fact]
    public async Task REM_009_no_other_app_paths()
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client);

        foreach (var path in new[] { "/api/app/", "/api/app/next", "/api/app/previous", "/api/app/events", "/api/app/State" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        foreach (var path in new[] { "/api/app/state", "/api/app/goto", "/api/app/screen/black", "/api/app/mode", "/api/app/stop" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(AppPost(path))).StatusCode);
        Assert.Equal(0, commands.Count);
    }

    // ---- SAFE-006 ----

    [Fact]
    public async Task SAFE_006_a_throwing_app_command_is_500_and_the_host_goes_on_answering()
    {
        var (_, client) = await Start(password: Password);
        WithPassword(client);
        commands.Fails = true;

        Assert.Equal(HttpStatusCode.InternalServerError, (await client.SendAsync(AppPost("/api/app/next"))).StatusCode);

        commands.Fails = false;
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(AppPost("/api/app/next"))).StatusCode);
    }

    [Fact]
    public async Task SAFE_006_a_throwing_remote_command_leaves_the_host_answering()
    {
        var (_, client) = await Start();
        WithCookie(client);
        commands.Fails = true;

        Assert.Equal(HttpStatusCode.InternalServerError, (await client.SendAsync(Post("/api/next"))).StatusCode);

        commands.Fails = false;
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(Post("/api/next"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
    }

    // ---- REM-002: the port ----

    [Fact]
    public async Task REM_002_port_in_use_reports_the_failure()
    {
        using var blocker = new TcpListener(IPAddress.IPv6Any, 0);
        blocker.Server.DualMode = true;
        blocker.Start();
        var port = ((IPEndPoint)blocker.LocalEndpoint).Port;
        await using var host = new RemoteHost(commands, pictures, Token, null, port);

        Assert.False(await host.StartAsync());
    }

    private static async Task<(string Kind, string Data)> NextEvent(StreamReader reader)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        string? kind = null;
        while (true)
        {
            var line = await reader.ReadLineAsync(timeout.Token) ?? throw new EndOfStreamException();
            if (line.StartsWith("event: ", StringComparison.Ordinal))
                kind = line["event: ".Length..];
            else if (line.StartsWith("data: ", StringComparison.Ordinal))
                return (kind!, line["data: ".Length..]);
        }
    }

    private static async Task WaitUntil(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 50; i++)
        {
            if (await condition())
                return;
            await Task.Delay(20);
        }

        Assert.Fail("condition not met");
    }

    /// <summary>TestServer leaves the caller's address empty: set it from <see cref="TestIp"/>, else a private one.</summary>
    private sealed class TestAddress : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[TestIp].FirstOrDefault() ?? "192.168.1.50");
                return nextMiddleware(context);
            });
            next(app);
        };
    }

    private sealed class FakeCommands : IRemoteCommands
    {
        public List<string> Calls { get; } = [];
        public int Count => Calls.Count;
        public bool Fails { get; set; }
        public void Next() => Calls.Add(Fails ? throw new InvalidOperationException("command fault") : "Next");
        public void Previous() => Calls.Add("Previous");

        /// <summary>What the UI thread does before <see cref="Settled"/> completes: publish the state after the command.</summary>
        public Func<Task> Settling { get; set; } = () => Task.CompletedTask;
        public Task Settled() => Settling();
        public void SetScreen(ScreenState screen) => Calls.Add($"Screen {screen}");
        public void GoToSlide(Id<ServiceItem> item, Id<Slide> slide) => Calls.Add($"GoTo {item} {slide}");
    }

    private sealed class FakePictures : IRemotePictures
    {
        public List<(Guid Item, Guid Slide, bool Medium)> Asked { get; } = [];
        public byte[]? Jpeg { get; set; } = [1, 2, 3];
        public bool Fails { get; set; }
        public bool Waits { get; set; }

        public Task<byte[]?> GetAsync(Id<ServiceItem> item, Id<Slide> slide, bool medium, CancellationToken cancel)
        {
            Asked.Add((item.Value, slide.Value, medium));
            return Fails ? throw new InvalidOperationException("picture fault")
                : Waits ? new TaskCompletionSource<byte[]?>().Task // the UI thread is busy closing the app
                : Task.FromResult(Jpeg);
        }
    }
}
