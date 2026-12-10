using System.Text.RegularExpressions;

namespace ChurchSlides.HelpBuild.Tests;

/// <summary>The real guide in <c>docs/user</c> builds cleanly, so <c>dotnet test</c> fails when it's broken (HLP-001, C11.1 goal).</summary>
public sealed partial class RealGuideTests
{
    public static string GuideFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ChurchSlides.slnx")))
            dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Solution folder not found."), "docs", "user");
    }

    [GeneratedRegex("""href="(?<file>[^"#:]+)(?:\#[^"]*)?" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex LocalHref();

    [Fact]
    public void HLP_001_Real_guide_builds_with_no_errors()
    {
        var output = Path.Combine(Path.GetTempPath(), "help-real-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = HelpBuilder.Build(GuideFolder(), output, "0.0.0");

            Assert.Empty(result.Errors);
            // The page template's own links (header, sidebar) aren't Markdown, so check every link in the output too.
            var broken = Directory.EnumerateFiles(output, "*.html", SearchOption.AllDirectories)
                .SelectMany(page => LocalHref().Matches(File.ReadAllText(page))
                    .Select(m => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(page)!, m.Groups["file"].Value)))
                    .Where(target => !File.Exists(target))
                    .Select(target => $"{Path.GetRelativePath(output, page)} → {Path.GetRelativePath(output, target)}"))
                .ToList();
            Assert.Empty(broken);
        }
        finally
        {
            if (Directory.Exists(output))
                Directory.Delete(output, recursive: true);
        }
    }
}
