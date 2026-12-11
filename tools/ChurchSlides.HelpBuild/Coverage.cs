using System.Text;

namespace ChurchSlides.HelpBuild;

/// <summary>
/// The coverage report of <c>--report</c> (C11.1 decision 15; USER-DOCS-PLAN 8.4): the skeleton topics still to write,
/// and the done MUST and SHOULD requirements (from <c>docs/TRACEABILITY.md</c>) that no topic's <c>covers</c> names.
/// It never fails the build.
/// </summary>
public static class Coverage
{
    // Requirements a user never sees: how the app is built and how fast it is (the second line added in W1).
    private static readonly HashSet<string> DeveloperOnly = new(StringComparer.Ordinal)
    {
        "PLT-002", "PLT-003", "PLT-005", "PLT-006", "PLT-007", "PLT-008",
        "CAT-005", "SLD-007", "SLD-022", "AUD-018", "AUD-020", "TMR-010", "TMR-011", "LIVE-031", "REM-007", "SCR-002", "SCR-005",
    };

    public static string Report(string sourceDir, string traceability)
    {
        var guide = HelpBuilder.Read(sourceDir, []);
        var covered = guide.Topics.SelectMany(t => t.Covers).ToHashSet(StringComparer.Ordinal);
        var skeletons = guide.Order.Where(WritingChecks.IsSkeleton).Select(t => t.Path).ToList();
        var uncovered = traceability.ReplaceLineEndings("\n").Split('\n')
            .Select(l => l.Trim().Trim('|').Split('|', StringSplitOptions.TrimEntries))
            .Where(c => c.Length >= 3 && c[1] is "MUST" or "SHOULD" && c[2] == "done" && !DeveloperOnly.Contains(c[0]) && !covered.Contains(c[0]))
            .Select(c => c[0])
            .ToList();

        return new StringBuilder()
            .Append($"Skeleton topics ({skeletons.Count}): {string.Join(", ", skeletons)}\n")
            .Append($"Requirements no topic covers ({uncovered.Count}): {string.Join(", ", uncovered)}\n")
            .ToString();
    }
}
