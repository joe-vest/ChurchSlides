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

    // {expression} in an interpolated string: code, not words.
    [GeneratedRegex(@"\{[^}]*\}")]
    private static partial Regex InterpolationHole();

    private static string AppSource()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ChurchSlides.slnx"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Solution folder not found."), "src", "ChurchSlides.App");
    }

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
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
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
        var found = File.ReadAllLines(Path.Combine(AppSource(), file))
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .SelectMany(line => StringLiteral().Matches(line).Select(m => InterpolationHole().Replace(m.Groups["value"].Value, "")))
            .Where(s => ItemWord().IsMatch(s))
            .ToList();

        Assert.Empty(found);
    }
}
