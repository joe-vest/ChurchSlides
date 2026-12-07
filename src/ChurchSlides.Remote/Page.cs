using Microsoft.AspNetCore.Http;

namespace ChurchSlides.Remote;

/// <summary>The phone page's three files, embedded in this assembly and read once (C8.1 decision 14).</summary>
internal static class Page
{
    private static readonly Dictionary<string, (byte[] Bytes, string Type)> Files = new()
    {
        ["index.html"] = (Read("index.html"), "text/html; charset=utf-8"),
        ["app.js"] = (Read("app.js"), "text/javascript; charset=utf-8"),
        ["app.css"] = (Read("app.css"), "text/css; charset=utf-8"),
    };

    public static Task Send(HttpContext context, string name)
    {
        var (bytes, type) = Files[name];
        context.Response.ContentType = type;
        context.Response.Headers.CacheControl = "no-cache"; // a new version of the app reaches the phones
        return context.Response.Body.WriteAsync(bytes).AsTask();
    }

    private static byte[] Read(string name)
    {
        using var stream = typeof(Page).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"Missing page file {name}.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
