using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Tests;

/// <summary>
/// The UI says Show (or Placeholder), never "item" (FRD section 3, UI wording; C5.2d decision 5). Code names such as
/// <c>ServiceItem</c> and <c>NextItem</c> stay, so only the words a person reads are checked.
/// </summary>
public sealed partial class UiWordingTests
{
    [GeneratedRegex(@"\bitems?\b", RegexOptions.IgnoreCase)]
    private static partial Regex ItemWord();

    // Text, Content, Header and ToolTip attributes whose value is plain text (not a {Binding} or other markup extension).
    [GeneratedRegex("""\b(?:Text|Content|Header|ToolTip)="(?<value>[^"{][^"]*)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex XamlLabel();

    // String literals in code; comment lines are skipped by the caller.
    [GeneratedRegex(""" "(?<value>(?:[^"\\]|\\.)*)" """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex StringLiteral();

    // Screen names are proper names (FRD section 3, Screens; C5.2f): "Show Editor", never "Show editor" or "the editor".
    [GeneratedRegex(@"\b(?:Show|Service|Template) editor\b|\b(?:operator|main) window\b|\b(?:the|its) editor\b")]
    private static partial Regex LowerCaseScreenName();

    // British spellings, and "tick" for a check box (C11.2 decision 13): the UI uses US spelling and "select".
    [GeneratedRegex(@"\b(?:licences?|colours?|centre[sd]?|cancell(?:ed|ing)|behaviours?|favourites?|catalogues?|greys?|labell(?:ed|ing)|(?:organi|recogni|customi|minimi|maximi|initiali)s\w*|(?:un)?tick(?:s|ed)?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BritishWord();

    // {expression} in an interpolated string: code, not words.
    [GeneratedRegex(@"\{[^}]*\}")]
    private static partial Regex InterpolationHole();

    private static string AppSource()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ChurchSlides.slnx"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Solution folder not found."), "src", "ChurchSlides.App");
    }

    private static string Source(string project) => Path.Combine(Path.GetDirectoryName(AppSource())!, project);

    private static bool IsBuildOutput(string file) =>
        file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}");

    private static IEnumerable<string> StringLiterals(string file) => File.ReadAllLines(file)
        .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
        .SelectMany(line => StringLiteral().Matches(line).Select(m => InterpolationHole().Replace(m.Groups["value"].Value, "")));

    private static IEnumerable<T> EveryKind<T>() =>
        typeof(T).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => (T)Activator.CreateInstance(a.DerivedType)!);

    [Fact]
    public void ACT_020_to_033_command_and_trigger_names_never_say_item()
    {
        var names = EveryKind<Command>().Select(ActionText.Name).Concat(EveryKind<ActionTrigger>().Select(ActionText.Name));

        Assert.DoesNotContain(names, n => ItemWord().IsMatch(n));
    }

    [Fact]
    public void LIVE_016_xaml_labels_never_say_item()
    {
        var found = Directory.EnumerateFiles(AppSource(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f))
            .SelectMany(f => XamlLabel().Matches(File.ReadAllText(f))
                .Select(m => m.Groups["value"].Value)
                .Where(label => ItemWord().IsMatch(label))
                .Select(label => $"{Path.GetFileName(f)}: {label}"))
            .ToList();

        Assert.Empty(found);
    }

    [Theory]
    [InlineData("OperatorViewModel.cs")]
    [InlineData("Editing/CommandRowViewModel.cs")]
    [InlineData("Services/ServiceEditorViewModel.cs")]
    public void ACT_023_LIVE_016_labels_in_view_models_never_say_item(string file)
    {
        var found = StringLiterals(Path.Combine(AppSource(), file))
            .Where(s => ItemWord().IsMatch(s))
            .ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void C5_2f_ui_text_uses_the_title_case_screen_names()
    {
        var code = new[] { "ChurchSlides.App", "ChurchSlides.Engine" }
            .SelectMany(p => Directory.EnumerateFiles(Source(p), "*.cs", SearchOption.AllDirectories))
            .Where(f => !IsBuildOutput(f))
            .SelectMany(f => StringLiterals(f).Select(s => $"{Path.GetFileName(f)}: {s}"));
        var xaml = Directory.EnumerateFiles(AppSource(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f))
            .SelectMany(f => XamlLabel().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Groups["value"].Value}"));

        var found = code.Concat(xaml).Where(s => LowerCaseScreenName().IsMatch(s)).ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void C11_2_ui_text_uses_us_spelling_and_select_not_tick()
    {
        var src = Path.GetDirectoryName(AppSource())!;
        var code = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f))
            .SelectMany(f => StringLiterals(f).Select(s => $"{Path.GetRelativePath(src, f)}: {s}"));
        var xaml = Directory.EnumerateFiles(AppSource(), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f))
            .SelectMany(f => XamlLabel().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Groups["value"].Value.Replace("_", "")}"));

        var found = code.Concat(xaml).Where(s => BritishWord().IsMatch(s)).ToList();
        Assert.True(found.Count == 0, string.Join(Environment.NewLine, found));
    }
}
