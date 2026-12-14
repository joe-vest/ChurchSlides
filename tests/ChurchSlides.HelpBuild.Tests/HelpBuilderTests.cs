using System.Text.RegularExpressions;

namespace ChurchSlides.HelpBuild.Tests;

/// <summary>The docs build (HLP-001, C11.1 decisions 2-6) against the small fixture guide in <c>Fixtures/good</c>.</summary>
public sealed partial class HelpBuilderTests : IDisposable
{
    private readonly FixtureGuide guide = new();

    public void Dispose() => guide.Dispose();

    private BuildResult Build() => guide.Build();

    private string Page(string path) => guide.Page(path);

    private void Change(string file, string from, string to) => guide.Change(file, from, to);

    [GeneratedRegex("""(?:href|src)="(?<url>[^"]*)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Url();

    [Fact]
    public void HLP_001_Build_writes_one_page_per_topic_with_sidebar_breadcrumb_and_prev_next()
    {
        var result = Build();

        Assert.Empty(result.Errors);
        foreach (var page in new[] { "index.html", "start/first-start.html", "start/install.html", "screens/home.html", "contents.html", "index-a-z.html", "help.css", "images/pic.png" })
            Assert.True(File.Exists(Path.Combine(guide.Output, page)), page);

        var install = Page("start/install.html");
        Assert.Contains("ChurchSlides Help 9.8.7", install);
        Assert.Contains("<h1>Install, update or remove ChurchSlides</h1>", install);
        Assert.Contains("""<a href="../index.html">Help</a> ▸ Getting started ▸ Install, update or remove ChurchSlides""", install);
        Assert.Contains("""<details open><summary>Getting started</summary>""", install);
        Assert.Contains("""<details><summary>Screen reference</summary>""", install);
        Assert.Contains("""<a href="../start/install.html" class="current" aria-current="page">""", install);
        Assert.Contains("""<a class="prev" href="../start/first-start.html">Previous: Choose your Library the first time</a>""", install);
        Assert.Contains("""<a class="next" href="../screens/home.html">Next: Home</a>""", install);
        Assert.Contains("<kbd>F1</kbd>", install); // raw HTML is kept

        var first = Page("start/first-start.html");
        Assert.DoesNotContain("class=\"prev\"", first);
        Assert.Contains("<h2>See also</h2>", first);
        Assert.Contains("""<a href="../start/install.html">Install, update or remove ChurchSlides</a>: Get ChurchSlides onto a computer.""", first);
        Assert.Contains("<table>", first); // pipe tables
        Assert.DoesNotContain("covers", first); // front matter isn't shown

        Assert.Contains("<a href=\"start/first-start.html\">", Page("index.html"));
        Assert.Contains("""<a href="screens/home.html">Home</a>: Run the Service from the operator screen.""", Page("contents.html"));
        Assert.Contains("screens/home#service-list", result.Targets);
        Assert.Contains("index", result.Targets);
    }

    [Fact]
    public void HLP_001_Links_to_md_become_html_and_keep_anchors()
    {
        Build();

        var first = Page("start/first-start.html");
        Assert.Contains("href=\"../screens/home.html#toolbar\"", first);
        Assert.Contains("href=\"install.html\"", first);
        Assert.Contains("href=\"../index.html\"", first);
        Assert.Contains("href=\"#steps\"", first);
        Assert.Contains("""<h2 id="steps">Steps</h2>""", first);
        Assert.DoesNotContain(".md\"", first);
    }

    [Theory]
    [InlineData("start/first-start.md", "(install.md)", "(setup.md)", "start/first-start.md:13: setup.md is no topic")]
    [InlineData("start/first-start.md", "#toolbar", "#tool-bar", "start/first-start.md:13: ../screens/home.md#tool-bar: screens/home.md has no heading #tool-bar")]
    [InlineData("start/first-start.md", "(#steps)", "(#stops)", "has no heading #stops")]
    [InlineData("start/first-start.md", "see-also: [install, home]", "see-also: [install, homes]", "start/first-start.md:7: see-also names 'homes', which is no topic")]
    [InlineData("start/first-start.md", "pic.png", "missing.png", "start/first-start.md:16: ../images/missing.png doesn't exist")]
    [InlineData("start/first-start.md", "![The Library prompt]", "![]", "start/first-start.md:16: the image ../images/pic.png has no alt text")]
    [InlineData("start/install.md", "(https://github.com/joe-vest/ChurchSlides)", "(/docs/user)", "start/install.md:9: /docs/user must be a relative link")]
    [InlineData("start/install.md", "id: install", "id: setup", "start/install.md:2: id 'setup' must be the file name 'install'")]
    [InlineData("start/install.md", "title: Install, update or remove ChurchSlides\n", "", "start/install.md:1: front matter has no 'title'")]
    [InlineData("start/install.md", "type: task", "type: how-to", "start/install.md:5: type 'how-to' must be one of")]
    [InlineData("start/install.md", "---\nid:", "id:", "start/install.md:1: no front matter")]
    [InlineData("index-see.yml", "Playlist: Service", "Playlist: Services", "index-see.yml:1: 'Playlist' sees 'Services', which has no index entries")]
    public void HLP_001_Build_fails_on_broken_link_anchor_see_also_or_image(string file, string from, string to, string error)
    {
        Change(file, from, to);

        var result = Build();

        Assert.Contains(result.Errors, e => e.Contains(error, StringComparison.Ordinal));
        Assert.False(Directory.Exists(guide.Output), "nothing is written when the guide has errors");
    }

    [Fact]
    public void HLP_001_Build_fails_when_contents_and_files_disagree()
    {
        File.WriteAllText(Path.Combine(guide.Source, "start", "extra.md"), "---\nid: extra\ntitle: Extra\nsummary: More.\ntype: task\n---\n");
        Change("contents.yml", "  - screens/home\n", "  - screens/home\n  - screens/catalog\n  - start/install\n");

        var errors = Build().Errors;

        Assert.Contains("start/extra.md:1: not in contents.yml", errors);
        Assert.Contains("contents.yml:6: 'screens/catalog' has no file screens/catalog.md", errors);
        Assert.Contains("contents.yml:6: 'start/install' is listed twice", errors);
    }

    [Fact]
    public void HLP_001_Front_matter_subset_parses_and_rejects_other_yaml_with_line()
    {
        var errors = new List<string>();
        var entries = FrontMatter.Parse(
            ["id: fill-placeholder", "summary: Choose the Show: the one for this slot.", "index: [Placeholder: filling, opening song]", "", "# a comment", "see-also: []"],
            2, "t.md", allowBlockLists: false, errors);

        Assert.Empty(errors);
        Assert.Equal("fill-placeholder", entries[0].Value);
        Assert.Equal("Choose the Show: the one for this slot.", entries[1].Value);
        Assert.Equal(["Placeholder: filling", "opening song"], entries[2].List);
        Assert.Equal(3, entries[1].Line);
        Assert.Empty(entries[3].List!);

        var block = FrontMatter.Parse(["Getting started:", "  - start/install", "  - start/first-start"], 1, "contents.yml", allowBlockLists: true, errors);
        Assert.Empty(errors);
        Assert.Equal(["start/install", "start/first-start"], block[0].List);

        FrontMatter.Parse(["id: a", "nested:", "  key: value", "list: [a, b", "id: b", "map: {a: 1}", "text: |", "key:value"], 10, "t.md", allowBlockLists: false, errors);
        Assert.Equal(
            ["t.md:11: 'nested' has no value", "t.md:12: unsupported YAML (only key: value, key: [a, b])", "t.md:13: the list for 'list' has no closing ]",
                "t.md:14: 'id' is given twice", "t.md:15: unsupported YAML (expected key: value)", "t.md:16: unsupported YAML (expected key: value)",
                "t.md:17: unsupported YAML (expected key: value)"],
            errors);
    }

    [Fact]
    public void HLP_001_Front_matter_list_items_in_double_quotes_lose_the_quotes_and_keep_their_commas()
    {
        var errors = new List<string>();
        var entries = FrontMatter.Parse(
            ["index: [\"Library: what it is\", \"PNG, JPEG and BMP\", backup, \"Changed elsewhere\": Reload]", "list: [\"open, a]"],
            2, "t.md", allowBlockLists: false, errors);

        Assert.Equal(["Library: what it is", "PNG, JPEG and BMP", "backup", "\"Changed elsewhere\": Reload"], entries[0].List);
        Assert.Equal(["t.md:3: the list for 'list' has a \" with no closing \""], errors);
    }

    [Fact]
    public void HLP_001_Index_page_lists_entries_two_levels_and_see_entries()
    {
        Build();

        var index = Page("index-a-z.html");
        Assert.Contains("""<li id="term-library">Library""", index);
        Assert.Contains("""<li>choosing: <a href="start/first-start.html">Choose your Library the first time</a></li>""", index);
        Assert.Contains("""<li>on a second computer: <a href="start/install.html">Install, update or remove ChurchSlides</a></li>""", index);
        Assert.Contains("""<li id="term-playlist">Playlist <em>see</em> <a href="#term-service">Service</a></li>""", index);
        Assert.Contains("""<li id="term-service">Service: <a href="start/first-start.html">""", index);
        Assert.True(index.IndexOf("id=\"letter-i\"", StringComparison.Ordinal) < index.IndexOf("id=\"letter-l\"", StringComparison.Ordinal));
    }

    [Fact]
    public void HLP_001_Pages_use_relative_paths_only()
    {
        Build();

        var rooted = Directory.EnumerateFiles(guide.Output, "*.html", SearchOption.AllDirectories)
            .SelectMany(f => Url().Matches(File.ReadAllText(f)).Select(m => (Page: Path.GetRelativePath(guide.Output, f), Url: m.Groups["url"].Value)))
            .Where(u => u.Url.StartsWith('/') || u.Url.StartsWith('\\') || (u.Url.Contains(':', StringComparison.Ordinal) && !u.Url.StartsWith("https://github.com/joe-vest/ChurchSlides", StringComparison.Ordinal)))
            .ToList();

        Assert.Empty(rooted);
    }
}
