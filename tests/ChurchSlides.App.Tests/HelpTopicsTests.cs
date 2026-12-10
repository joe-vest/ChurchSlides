using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using ChurchSlides.HelpBuild;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests;

/// <summary>Help and F1 (HLP-001..003, C11.1 decisions 8-11): every window and tab has a page in the guide, and pages open as planned.</summary>
public sealed partial class HelpTopicsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "help-open-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> opened = [];
    private readonly List<string> messages = [];

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private static string Solution()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ChurchSlides.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Solution folder not found.");
    }

    private static IEnumerable<string> AppXaml() => Directory.EnumerateFiles(Path.Combine(Solution(), "src", "ChurchSlides.App"), "*.xaml", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    [GeneratedRegex(@"<TabItem\b[^>]*>")]
    private static partial Regex TabItemTag();

    [GeneratedRegex("""app:HelpTopics\.Anchor="(?<anchor>[^"]+)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex AnchorAttribute();

    [GeneratedRegex("""x:Class="(?<type>[^"]+)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex XamlClass();

    private HelpOpener Opener(bool withGuide = true)
    {
        var help = Path.Combine(root, "help");
        if (withGuide)
        {
            Directory.CreateDirectory(Path.Combine(help, "screens"));
            File.WriteAllText(Path.Combine(help, "index.html"), "home");
            File.WriteAllText(Path.Combine(help, "screens", "show-editor.html"), "show editor");
        }
        return new HelpOpener(help, Path.Combine(root, "cache"), opened.Add, messages.Add);
    }

    [Fact]
    public void HLP_001_Help_opens_help_home()
    {
        Opener().Open(HelpTopics.Home);

        Assert.Equal([Path.Combine(root, "help", "index.html")], opened);
        Assert.Empty(messages);
    }

    [Fact]
    public void HLP_002_Every_window_type_has_a_help_page()
    {
        var windows = typeof(HelpTopics).Assembly.GetTypes().Where(t => typeof(Window).IsAssignableFrom(t) && !t.IsAbstract);

        Assert.Empty(windows.Where(t => HelpTopics.PageFor(t) is null).Select(t => t.Name));
    }

    [Fact]
    public void HLP_002_Every_tab_has_an_anchor()
    {
        var missing = AppXaml()
            .SelectMany(f => TabItemTag().Matches(File.ReadAllText(f)).Where(m => !AnchorAttribute().IsMatch(m.Value)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void HLP_002_Every_F1_target_exists_in_the_built_guide()
    {
        var guide = HelpBuilder.Build(Path.Combine(Solution(), "docs", "user"), null, "");
        var app = typeof(HelpTopics).Assembly;
        var tabTargets = AppXaml().SelectMany(f =>
        {
            var text = File.ReadAllText(f);
            var page = XamlClass().Match(text) is { Success: true } c && app.GetType(c.Groups["type"].Value) is { } type ? HelpTopics.PageFor(type) : null;
            return AnchorAttribute().Matches(text).Select(m => $"{page ?? Path.GetFileName(f) + " (no page)"}#{m.Groups["anchor"].Value}");
        });

        var targets = HelpTopics.Pages.Values.Concat(tabTargets).Append(HelpTopics.Home).ToList();

        Assert.Empty(guide.Errors);
        Assert.Contains("screens/show-editor#audio", targets);
        Assert.DoesNotContain(targets, t => !guide.Targets.Contains(t));
    }

    [Fact]
    public void HLP_002_Target_follows_the_selected_tab() => Sta.Run(() =>
    {
        var details = new TabItem { Header = "Details" };
        var audio = new TabItem { Header = "Audio" };
        HelpTopics.SetAnchor(details, "details");
        HelpTopics.SetAnchor(audio, "audio");
        var tabs = new TabControl { Items = { details, audio } };
        var window = new Window { Content = new Grid { Children = { tabs } } };

        audio.IsSelected = true;
        Assert.Equal("screens/show-editor#audio", HelpTopics.WithAnchor("screens/show-editor", window));
        details.IsSelected = true;
        Assert.Equal("screens/show-editor#details", HelpTopics.WithAnchor("screens/show-editor", window));
        Assert.Equal("screens/dialogs#phone-remote", HelpTopics.WithAnchor("screens/dialogs#phone-remote", window));
        Assert.Null(HelpTopics.TargetFor(window)); // a plain window with no owner has no page; the app opens Help home
    });

    [Fact]
    public void HLP_002_Target_with_anchor_opens_a_redirect_page()
    {
        Opener().Open("screens/show-editor#audio");

        var redirect = Path.Combine(root, "cache", HelpOpener.RedirectFile);
        Assert.Equal([redirect], opened);
        var url = new Uri(Path.Combine(root, "help", "screens", "show-editor.html")).AbsoluteUri + "#audio";
        Assert.Contains($"""<meta http-equiv="refresh" content="0; url={url}">""", File.ReadAllText(redirect));
    }

    [Fact]
    public void HLP_002_Target_without_anchor_opens_the_page()
    {
        Opener().Open("screens/show-editor");

        Assert.Equal([Path.Combine(root, "help", "screens", "show-editor.html")], opened);
        Assert.False(File.Exists(Path.Combine(root, "cache", HelpOpener.RedirectFile)));
    }

    [Fact]
    public void HLP_002_A_folder_with_spaces_and_a_hash_is_escaped_in_the_redirect()
    {
        var help = Path.Combine(root, "Jo #2", "help");
        Directory.CreateDirectory(Path.Combine(help, "screens"));
        File.WriteAllText(Path.Combine(help, "screens", "settings.html"), "settings");

        new HelpOpener(help, Path.Combine(root, "cache"), opened.Add, messages.Add).Open("screens/settings#this-computer");

        Assert.Contains("Jo%20%232/help/screens/settings.html#this-computer", File.ReadAllText(Path.Combine(root, "cache", HelpOpener.RedirectFile)));
    }

    [Fact]
    public void HLP_002_A_redirect_that_cannot_be_written_opens_the_page_without_its_anchor()
    {
        var help = Path.Combine(root, "help");
        Opener();
        File.WriteAllText(Path.Combine(root, "cache-is-a-file"), "");
        var log = new List<string>();

        new HelpOpener(help, Path.Combine(root, "cache-is-a-file"), opened.Add, messages.Add, log.Add).Open("screens/show-editor#audio");

        Assert.Equal([Path.Combine(help, "screens", "show-editor.html")], opened);
        Assert.Single(log);
    }

    [Fact]
    public void HLP_003_Missing_guide_shows_message_with_folder_and_online_copy_and_opens_nothing()
    {
        var opener = Opener(withGuide: false);

        opener.Open(HelpTopics.Home);
        opener.Open("screens/settings#bibles");

        Assert.Empty(opened);
        Assert.Equal(2, messages.Count);
        Assert.Contains(Path.Combine(root, "help"), messages[0]);
        Assert.Contains(HelpOpener.OnlineCopy, messages[0]);
    }
}
