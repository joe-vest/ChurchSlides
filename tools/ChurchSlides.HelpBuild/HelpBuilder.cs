using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using static ChurchSlides.HelpBuild.PageShell;

namespace ChurchSlides.HelpBuild;

/// <summary>The outcome of a build. <see cref="Targets"/> holds every page and heading a link or F1 can reach ("screens/show-editor", "screens/show-editor#audio").</summary>
public sealed record BuildResult(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, IReadOnlySet<string> Targets);

/// <summary>
/// Turns the guide's Markdown (<c>docs/user</c>) into plain offline HTML (HLP-001, C11.1): one page per topic with the
/// sidebar, breadcrumb, Previous / Next and See also, plus the Contents and Index pages. It checks the guide as it goes
/// and writes nothing when anything is wrong (decision 5).
/// </summary>
public static class HelpBuilder
{
    public const string PageTemplate = "_page.html";
    public const string ContentsFile = "contents.yml";
    public const string IndexSeeFile = "index-see.yml";
    public const string StyleSheet = "help.css";
    public const string ImagesFolder = "images";

    private static readonly string[] Types = ["home", "task", "concept", "screen", "reference", "troubleshooting"];

    // Decision 3: pipe tables, GitHub-style heading ids (so anchors match GitHub's view), front matter skipped, raw HTML kept.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .UseYamlFrontMatter()
        .Build();

    /// <summary>Builds the guide in <paramref name="sourceDir"/> into <paramref name="outDir"/>, or only checks it when that is null.</summary>
    public static BuildResult Build(string sourceDir, string? outDir, string version)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        var guide = Read(sourceDir, errors);
        var templatePath = Path.Combine(sourceDir, PageTemplate);
        foreach (var name in new[] { PageTemplate, StyleSheet, Search.ScriptFile }.Where(n => !File.Exists(Path.Combine(sourceDir, n))))
            errors.Add($"{name}: missing");

        var topics = guide.Topics;
        var byId = topics.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());
        var labels = WritingChecks.ReadLabels(sourceDir, errors);
        foreach (var topic in topics)
        {
            CheckLinks(sourceDir, topic, topics, errors);
            foreach (var id in topic.SeeAlso.Where(id => !byId.ContainsKey(id)))
                errors.Add($"{topic.SourceFile}:{topic.SeeAlsoLine}: see-also names '{id}', which is no topic");
            WritingChecks.Check(topic, labels, errors, warnings);
        }
        var indexBody = IndexPage.Build(topics, guide.See, IndexSeeFile, errors);

        var targets = new HashSet<string>(StringComparer.Ordinal) { "contents", "index-a-z" };
        foreach (var topic in topics)
        {
            targets.Add(topic.Path);
            targets.UnionWith(topic.Anchors.Select(a => topic.Path + "#" + a));
        }

        if (outDir is not null && errors.Count == 0)
            Write(sourceDir, outDir, version, File.ReadAllText(templatePath), guide, byId, indexBody);
        return new BuildResult(errors, warnings, targets);
    }

    /// <summary>Reads the contents, the <i>see</i> entries and every topic, in contents order, adding what's wrong to <paramref name="errors"/>.</summary>
    internal static Guide Read(string sourceDir, List<string> errors)
    {
        var parts = ReadContents(sourceDir, errors);
        var see = ReadYaml(sourceDir, IndexSeeFile, required: false, errors);
        var topics = ReadTopics(sourceDir, errors);
        var byPath = topics.ToDictionary(t => t.Path);
        return new Guide(parts, topics, byPath, Order(parts, topics, byPath, errors), see);
    }

    private static List<Part> ReadContents(string sourceDir, List<string> errors)
    {
        var parts = new List<Part>();
        foreach (var entry in ReadYaml(sourceDir, ContentsFile, required: true, errors))
        {
            if (entry.List is null)
                errors.Add($"{ContentsFile}:{entry.Line}: '{entry.Key}' must list its topics as - part/id lines");
            else
                parts.Add(new Part(entry.Key, entry.List, entry.Line));
        }
        return parts;
    }

    private static IReadOnlyList<YamlEntry> ReadYaml(string sourceDir, string name, bool required, List<string> errors)
    {
        var path = Path.Combine(sourceDir, name);
        if (File.Exists(path))
            return FrontMatter.Parse(File.ReadAllLines(path), 1, name, allowBlockLists: true, errors);
        if (required)
            errors.Add($"{name}: missing");
        return [];
    }

    private static List<Topic> ReadTopics(string sourceDir, List<string> errors)
    {
        var topics = new List<Topic>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(sourceDir, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(file).StartsWith('_'))
                continue;
            var relative = Path.GetRelativePath(sourceDir, file).Replace('\\', '/');
            if (ReadTopic(file, relative, errors) is not { } topic)
                continue;
            if (!ids.Add(topic.Id))
                errors.Add($"{relative}:2: the id '{topic.Id}' is used by another topic too");
            topics.Add(topic);
        }
        return topics;
    }

    private static Topic? ReadTopic(string file, string relative, List<string> errors)
    {
        var text = File.ReadAllText(file);
        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        var count = errors.Count;
        if (FrontMatter.ReadHeader(lines, relative, errors) is not { } header)
            return null;

        var fields = header.ToDictionary(e => e.Key);
        string? Text(string key)
        {
            if (!fields.TryGetValue(key, out var e))
            {
                errors.Add($"{relative}:1: front matter has no '{key}'");
                return null;
            }
            if (e.Value is null)
                errors.Add($"{relative}:{e.Line}: '{key}' must be a single value");
            return e.Value;
        }
        IReadOnlyList<string> List(string key) => fields.TryGetValue(key, out var e) ? e.List ?? [e.Value!] : [];

        var name = Path.GetFileNameWithoutExtension(file);
        var id = Text("id");
        var title = Text("title");
        var summary = Text("summary");
        var type = Text("type");
        if (id is not null && id != name)
            errors.Add($"{relative}:{fields["id"].Line}: id '{id}' must be the file name '{name}'");
        if (type is not null && !Types.Contains(type))
            errors.Add($"{relative}:{fields["type"].Line}: type '{type}' must be one of {string.Join(", ", Types)}");
        foreach (var unknown in header.Where(e => e.Key is not ("id" or "title" or "summary" or "type" or "index" or "see-also" or "covers")))
            errors.Add($"{relative}:{unknown.Line}: unknown front matter key '{unknown.Key}'");
        if (errors.Count > count)
            return null;

        var document = Markdown.Parse(text, Pipeline);
        var anchors = document.Descendants<HeadingBlock>().Select(h => h.GetAttributes().Id).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var path = relative[..^".md".Length];
        return new Topic
        {
            Path = name == Topic.HomeId && !relative.Contains('/') ? "index" : path,
            SourceFile = relative,
            Id = id!,
            Title = title!,
            Summary = summary!,
            Type = type!,
            Index = List("index"),
            SeeAlso = List("see-also"),
            SeeAlsoLine = fields.TryGetValue("see-also", out var s) ? s.Line : 1,
            TitleLine = fields["title"].Line,
            SummaryLine = fields["summary"].Line,
            IndexLine = fields.TryGetValue("index", out var ix) ? ix.Line : 1,
            Covers = List("covers"),
            Document = document,
            Anchors = anchors,
        };
    }

    /// <summary>The topics in contents order (Previous / Next follow it). Contents and files must agree (USER-DOCS-PLAN 6.2).</summary>
    private static List<Topic> Order(List<Part> parts, List<Topic> topics, Dictionary<string, Topic> byPath, List<string> errors)
    {
        var order = new List<Topic>();
        foreach (var part in parts)
            foreach (var path in part.Paths)
            {
                if (!byPath.TryGetValue(path, out var topic) || topic.Path == "index")
                    errors.Add($"{ContentsFile}:{part.Line}: '{path}' has no file {path}.md");
                else if (topic.Part is not null)
                    errors.Add($"{ContentsFile}:{part.Line}: '{path}' is listed twice");
                else
                {
                    topic.Part = part;
                    order.Add(topic);
                }
            }
        foreach (var topic in topics.Where(t => t.Part is null && t.Path != "index"))
            errors.Add($"{topic.SourceFile}:1: not in {ContentsFile}");
        return order;
    }

    /// <summary>
    /// Checks every link and image, and points <c>.md</c> links at the <c>.html</c> pages (decision 3: by walking the link
    /// nodes, not with a regex). Only relative links are allowed, so the pages work from <c>file://</c> (decision 4).
    /// </summary>
    private static void CheckLinks(string sourceDir, Topic topic, List<Topic> topics, List<string> errors)
    {
        var folder = Path.GetDirectoryName(Path.Combine(sourceDir, topic.SourceFile))!;
        foreach (var link in topic.Document.Descendants<LinkInline>())
        {
            var where = $"{topic.SourceFile}:{link.Line + 1}";
            var url = link.Url ?? "";
            if (link.IsImage && !link.Descendants<LiteralInline>().Any(l => l.Content.Length > 0))
                errors.Add($"{where}: the image {url} has no alt text");
            if (IsExternal(url))
                continue;
            if (url.StartsWith('/') || url.StartsWith('\\'))
            {
                errors.Add($"{where}: {url} must be a relative link");
                continue;
            }

            var hash = url.IndexOf('#', StringComparison.Ordinal);
            var file = hash < 0 ? url : url[..hash];
            var anchor = hash < 0 ? null : url[(hash + 1)..];
            var target = topic;
            if (file.Length > 0)
            {
                var full = Path.GetFullPath(Path.Combine(folder, Uri.UnescapeDataString(file)));
                if (!file.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                {
                    if (!File.Exists(full))
                        errors.Add($"{where}: {url} doesn't exist");
                    continue;
                }
                var relative = Path.GetRelativePath(sourceDir, full).Replace('\\', '/');
                target = topics.FirstOrDefault(t => t.SourceFile == relative);
                if (target is null)
                {
                    errors.Add($"{where}: {url} is no topic");
                    continue;
                }
                var html = file[..^".md".Length] + ".html";
                if (target.Path == "index")
                    html = html[..^(Topic.HomeId + ".html").Length] + "index.html"; // Help home is index.html (decision 6)
                link.Url = html + (anchor is null ? "" : "#" + anchor);
            }
            if (anchor is not null && !target.Anchors.Contains(anchor))
                errors.Add($"{where}: {url}: {target.SourceFile} has no heading #{anchor}");
        }
    }

    private static bool IsExternal(string url) => url.Contains("://", StringComparison.Ordinal) || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);

    private static void Write(string sourceDir, string outDir, string version, string template, Guide guide, Dictionary<string, Topic> byId, string indexBody)
    {
        var (parts, topics, byPath, order, _) = guide;
        void Page(string path, string title, string summary, string breadcrumb, Topic? current, string body, string seeAlso, string prevNext)
        {
            var root = Topic.RootFor(path);
            var html = Fill(template, new Dictionary<string, string>
            {
                ["title"] = Encode(title),
                ["summary"] = Encode(summary),
                ["breadcrumb"] = breadcrumb,
                ["sidebar"] = Sidebar(parts, byPath, current, root),
                ["body"] = body,
                ["see-also"] = seeAlso,
                ["prev-next"] = prevNext,
                ["version"] = Encode(version),
                ["root"] = root,
            });
            var file = Path.Combine(outDir, path.Replace('/', Path.DirectorySeparatorChar) + ".html");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, html);
        }

        foreach (var topic in topics)
        {
            var writer = new StringWriter();
            var renderer = new HtmlRenderer(writer);
            Pipeline.Setup(renderer);
            renderer.Render(topic.Document);
            var isHome = topic.Path == "index";
            Page(topic.Path, topic.Title, topic.Summary, Breadcrumb(topic.Part?.Title, isHome ? null : topic.Title, topic.Root), topic,
                writer.ToString(), SeeAlso(topic.SeeAlso.Where(byId.ContainsKey).Select(id => byId[id]), topic.Root), PrevNext(order, topic, topic.Root));
        }
        Page("contents", "Contents", "Every topic in the guide, in order.", Breadcrumb(null, "Contents", ""), null, Contents(parts, byPath), "", "");
        Page("index-a-z", "Index", "Words and where to find them, A to Z.", Breadcrumb(null, "Index", ""), null, indexBody, "", "");

        foreach (var name in new[] { StyleSheet, Search.ScriptFile })
            File.Copy(Path.Combine(sourceDir, name), Path.Combine(outDir, name), overwrite: true);
        File.WriteAllText(Path.Combine(outDir, Search.DataFile), Search.Data(topics, guide.See));
        var images = Path.Combine(sourceDir, ImagesFolder);
        if (Directory.Exists(images))
            foreach (var image in Directory.EnumerateFiles(images, "*", SearchOption.AllDirectories))
            {
                var to = Path.Combine(outDir, Path.GetRelativePath(sourceDir, image));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(image, to, overwrite: true);
            }
    }
}
