using System.Collections.Immutable;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Engine.Check;

/// <summary>
/// The pre-service check (CHK-001, ARCH 6.7): runs every rule over the Service and returns its warnings. Advisory only:
/// nothing waits on it (DEC-012).
/// </summary>
public static class ServiceCheck
{
    /// <summary>The rules in the order they run (C6.2 decision 4).</summary>
    private static readonly ImmutableArray<ICheckRule> Rules =
    [
        new PlaceholderRule(), new MissingShowRule(), new ScriptureRule(), new VariableRule(), new MissingMediaRule(), new SongDetailsRule(),
        new SongCcliRule(), new MissingFontRule(), new OverflowRule(), new TemplateRule(), new ActionTargetRule(), new CueSlideRule(),
        new TimerTokenRule(), new ActionCycleRule(), new LibraryRule(), new OutputDisplayRule(),
    ];

    /// <summary>Every warning, rule by rule; a (rule, target) pair appears once, at its first occurrence.</summary>
    public static IReadOnlyList<CheckWarning> Run(CheckInput input)
    {
        var context = new CheckContext(input);
        return [.. Rules.SelectMany(rule => rule.Check(context)).DistinctBy(w => (w.Rule, w.Target))];
    }

    /// <summary>The warnings this Service hasn't dismissed (CHK-002).</summary>
    public static IReadOnlyList<CheckWarning> Visible(IEnumerable<CheckWarning> warnings, ServiceState state) =>
        [.. warnings.Where(w => !IsDismissed(w, state))];

    public static bool IsDismissed(CheckWarning warning, ServiceState state) =>
        state.Dismissals.Any(d => d.Rule == warning.Rule && d.Target == warning.Target);
}
