using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>An entry of the Actions tab's left list: the Show, a slide, the Service or an item, with its mark.</summary>
public sealed record ActionOwnerRow(string Name, string? Mark);

/// <summary>An item a Service editor's Go to slide or Go to item can pick, with its slides (Skipped ones too, LIVE-017).</summary>
public sealed record ActionTargetItem(Id<ServiceItem> ItemId, string Name, IReadOnlyList<EditorChoice<Id<Slide>>> Slides);

/// <summary>
/// What the pickers offer (C5.2 decision 11). In the Show editor (<see cref="InService"/> false): this Show's slides.
/// In the Service editor: the Service's items and their slides. Both: the Library's Timers A–Z.
/// </summary>
public sealed record ActionTargets(bool InService, IReadOnlyList<EditorChoice<Id<Slide>>> Slides, IReadOnlyList<ActionTargetItem> Items, IReadOnlyList<string> TimerNames)
{
    /// <summary>"3. Coffee" for every slide of a Show; Skipped ones end in "(skipped)" when <paramref name="isSkipped"/> says so.</summary>
    public static IReadOnlyList<EditorChoice<Id<Slide>>> SlidesOf(Show? show, Func<int, bool>? isSkipped = null) => show is null
        ? []
        : [.. show.Slides.Select((s, n) => new EditorChoice<Id<Slide>>(s.Id, $"{n + 1}. {ServiceItemRow.SlideText(s, n)}" + (isSkipped?.Invoke(n) == true ? " (skipped)" : "")))];

    public static IReadOnlyList<string> TimersOf(LibrarySettings settings) =>
        [.. settings.Timers.Select(t => t.Name).Order(StringComparer.CurrentCultureIgnoreCase)];
}

/// <summary>
/// The Actions of one owner (a slide, the Show, the Service or an item) at one level (C5.2 decision 10): When, Wait,
/// Then for each Action. Every change goes through <c>set</c>, which the editor records as one undo step and then calls
/// <see cref="Refresh"/>. Rows stay the same objects while the list keeps its shape, so a typed wait keeps the focus.
/// </summary>
public sealed class ActionListViewModel : ObservableObject
{
    private readonly Func<ImmutableArray<TriggeredAction>> get;
    private readonly Action<ImmutableArray<TriggeredAction>> set;
    private readonly Func<ActionTargets> targets;
    private IReadOnlyList<ActionRowViewModel> rows = [];
    private string heading;

    /// <param name="ownerItem">The item whose Actions these are (ServiceItem level): its slides come first in Go to slide.</param>
    public ActionListViewModel(
        ActionLevel level,
        string heading,
        Func<ImmutableArray<TriggeredAction>> get,
        Action<ImmutableArray<TriggeredAction>> set,
        Func<ActionTargets> targets,
        Id<ServiceItem>? ownerItem = null)
    {
        Level = level;
        this.heading = heading;
        this.get = get;
        this.set = set;
        this.targets = targets;
        OwnerItem = ownerItem;
        TriggerChoices = [.. ActionRules.TriggersFor(level).Select(t => new EditorChoice<ActionTrigger>(t, ActionText.Name(t)))];
        CommandChoices = [.. ActionRules.CommandsFor(level).Select(c => new EditorChoice<Command>(c, ActionText.Name(c)))];
        Targets = targets();
        Refresh();
    }

    public ActionLevel Level { get; }

    public Id<ServiceItem>? OwnerItem { get; }

    /// <summary>"Slide 3 "Coffee" Actions", "Show Actions", "Service Actions".</summary>
    public string Heading
    {
        get => heading;
        internal set => SetProperty(ref heading, value);
    }

    /// <summary>Under the heading at the Service Item level, so a Service entry's Actions aren't taken for the Show's own (C5.2d decision 3).</summary>
    public string? Hint => Level == ActionLevel.ServiceItem ? "These run only in this Service. The Show's own Actions are in the Show Editor." : null;

    public bool HasHint => Hint is not null;

    /// <summary>When: only the triggers allowed at this level (ACT-010..016).</summary>
    public IReadOnlyList<EditorChoice<ActionTrigger>> TriggerChoices { get; }

    /// <summary>Then: Go to item only in the Service editor (decision 11).</summary>
    public IReadOnlyList<EditorChoice<Command>> CommandChoices { get; }

    public ActionTargets Targets { get; private set; }

    public IReadOnlyList<ActionRowViewModel> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    public bool IsEmpty => rows.Count == 0;

    internal ImmutableArray<TriggeredAction> Current => get();

    /// <summary>The first of the Library's Timers, for a new Timer trigger or command; empty when there is none.</summary>
    internal string FirstTimer => Targets.TimerNames.FirstOrDefault() ?? "";

    /// <summary>Add Action: the first allowed trigger, no wait, Next slide.</summary>
    public void Add() => Apply(ActionEditing.Add(Current, Level, FirstTimer));

    /// <summary>A change to the list: one undo step when it changed anything.</summary>
    internal void Apply(ImmutableArray<TriggeredAction> changed)
    {
        if (changed != Current) set(changed);
    }

    /// <summary>The Actions or the targets may have changed: rows are updated in place, or rebuilt when the count changed.</summary>
    public void Refresh()
    {
        Targets = targets();
        var actions = Current;
        if (rows.Count != actions.Length) Rows = [.. actions.Select((_, i) => new ActionRowViewModel(this, i))];
        foreach (var row in rows) row.Update();
        OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>
    /// A command of the picked kind with its first target: in the Show editor its first slide; in the Service editor the
    /// owner item's first slide, else the first item that has slides; the first item; the first Timer.
    /// </summary>
    internal Command DefaultFor(Command kind) => kind switch
    {
        GoToSlide => new GoToSlide { Target = DefaultSlideTarget() },
        GoToItem => new GoToItem { ItemId = Targets.Items.FirstOrDefault()?.ItemId ?? default },
        StartTimer => new StartTimer { TimerName = FirstTimer },
        StopTimer => new StopTimer { TimerName = FirstTimer },
        _ => kind,
    };

    private SlideTarget DefaultSlideTarget()
    {
        if (!Targets.InService) return new SlideTarget(Targets.Slides.FirstOrDefault()?.Value ?? default);
        var item = Targets.Items.FirstOrDefault(i => i.ItemId == OwnerItem && i.Slides.Count > 0) ?? Targets.Items.FirstOrDefault(i => i.Slides.Count > 0);
        return item is null ? new SlideTarget(default) : new SlideTarget(item.Slides[0].Value, item.ItemId);
    }
}
