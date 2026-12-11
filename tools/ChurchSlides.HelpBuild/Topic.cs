using Markdig.Syntax;

namespace ChurchSlides.HelpBuild;

/// <summary>A part of the contents (<c>contents.yml</c>): its title and its topics' paths, in order.</summary>
internal sealed record Part(string Title, IReadOnlyList<string> Paths, int Line);

/// <summary>The guide as read: its parts, its topics (by output path too), the topics in contents order, and the <i>see</i> entries.</summary>
internal sealed record Guide(List<Part> Parts, List<Topic> Topics, Dictionary<string, Topic> ByPath, List<Topic> Order, IReadOnlyList<YamlEntry> See);

/// <summary>
/// One Markdown topic. <see cref="Path"/> is its output path without <c>.html</c> ("screens/show-editor"; Help home is
/// "index"), which is also its F1 target.
/// </summary>
internal sealed class Topic
{
    public const string HomeId = "help-home";

    public required string Path { get; init; }
    public required string SourceFile { get; init; } // "screens/show-editor.md", relative to the guide folder
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public required string Type { get; init; }
    public required IReadOnlyList<string> Index { get; init; }
    public required IReadOnlyList<string> SeeAlso { get; init; }
    public required int SeeAlsoLine { get; init; }
    public required int TitleLine { get; init; }
    public required int SummaryLine { get; init; }
    public required int IndexLine { get; init; }
    public required IReadOnlyList<string> Covers { get; init; }
    public required MarkdownDocument Document { get; init; }
    public required IReadOnlySet<string> Anchors { get; init; }
    public Part? Part { get; set; }

    /// <summary>"../" for each folder the page is in, so links work from <c>file://</c> anywhere (decision 4).</summary>
    public string Root => RootFor(Path);

    public static string RootFor(string path) => string.Concat(Enumerable.Repeat("../", path.Count(c => c == '/')));
}
