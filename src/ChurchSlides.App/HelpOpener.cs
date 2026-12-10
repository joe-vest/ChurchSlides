using System.Net;

namespace ChurchSlides.App;

/// <summary>
/// Opens a guide page in the default browser (HLP-001..003, C11.1 decisions 9 and 10). Nothing is embedded (PLT-004).
/// Windows drops a <c>#anchor</c> when it hands a <c>file:</c> URL to a browser, so a target with an anchor opens a
/// one-line redirect page written to the cache folder. A missing guide shows one message and opens nothing.
/// </summary>
public sealed class HelpOpener(string helpFolder, string cacheFolder, Action<string> shellOpen, Action<string> showMessage, Action<string>? log = null)
{
    public const string OnlineCopy = "https://github.com/joe-vest/ChurchSlides/tree/main/docs/user";
    public const string RedirectFile = "help-open.html";

    /// <summary>Opens <paramref name="target"/>: "index", "screens/show-editor" or "screens/show-editor#audio".</summary>
    public void Open(string target)
    {
        var hash = target.IndexOf('#', StringComparison.Ordinal);
        var page = hash < 0 ? target : target[..hash];
        var file = Path.Combine(helpFolder, page.Replace('/', Path.DirectorySeparatorChar) + ".html");
        if (!File.Exists(file))
        {
            showMessage($"The ChurchSlides Help files can't be found. They belong in this folder:\n{helpFolder}\n\nYou can read the guide online:\n{OnlineCopy}");
            return;
        }
        if (hash < 0)
        {
            shellOpen(file);
            return;
        }

        var url = new Uri(file).AbsoluteUri + "#" + Uri.EscapeDataString(target[(hash + 1)..]);
        var redirect = Path.Combine(cacheFolder, RedirectFile);
        try
        {
            Directory.CreateDirectory(cacheFolder);
            var encoded = WebUtility.HtmlEncode(url);
            File.WriteAllText(redirect,
                $"<!DOCTYPE html><meta charset=\"utf-8\"><meta http-equiv=\"refresh\" content=\"0; url={encoded}\"><title>ChurchSlides Help</title><a href=\"{encoded}\">ChurchSlides Help</a>");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log?.Invoke($"Couldn't write the Help redirect page, opening the page without its heading: {e.Message}");
            shellOpen(file);
            return;
        }
        shellOpen(redirect);
    }
}
