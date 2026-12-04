using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>
/// One command of an Action (C5.2 decisions 10, 11): its kind, and its target where it has one. Go to slide picks one of
/// this Show's slides in the Show editor, an item and then one of its slides in the Service editor; Go to item picks an
/// item; Start and Stop Timer pick one of the Library's Timers. A target that no longer exists shows as missing.
/// </summary>
public sealed class CommandRowViewModel : ObservableObject
{
    public const string MissingSlide = "Missing slide";
    public const string MissingItem = "Missing Show";

    private readonly ActionRowViewModel row;
    private IReadOnlyList<EditorChoice<Id<ServiceItem>?>> itemChoices = [];
    private IReadOnlyList<EditorChoice<Id<Slide>>> slideChoices = [];
    private IReadOnlyList<string> timerNames = [];

    internal CommandRowViewModel(ActionRowViewModel row, int index)
    {
        this.row = row;
        Index = index;
    }

    public int Index { get; }

    public int Number => Index + 1;

    private Command Command => row.Action.Commands[Index];

    private ActionListViewModel List => row.List;

    private ActionTargets Targets => List.Targets;

    public IReadOnlyList<EditorChoice<Command>> Kinds => List.CommandChoices;

    /// <summary>The command's kind; picking another one gives it its first target (<see cref="ActionListViewModel.DefaultFor"/>).</summary>
    public EditorChoice<Command>? Kind
    {
        get => Kinds.FirstOrDefault(c => ActionRules.SameKind(c.Value, Command));
        set
        {
            if (value is not null && !ActionRules.SameKind(value.Value, Command)) Set(List.DefaultFor(value.Value));
        }
    }

    public bool IsGoToSlide => Command is GoToSlide;

    /// <summary>Go to slide in the Service editor: an item first, then its slide.</summary>
    public bool PicksItem => Command is GoToItem || (Command is GoToSlide && Targets.InService);

    public bool PicksTimer => Command is StartTimer or StopTimer;

    /// <summary>Go to item: every item. Go to slide: the items with slides.</summary>
    public IReadOnlyList<EditorChoice<Id<ServiceItem>?>> ItemChoices
    {
        get => itemChoices;
        private set => SetProperty(ref itemChoices, value);
    }

    public EditorChoice<Id<ServiceItem>?>? SelectedItem
    {
        get => TryItem(Command, out var id) ? itemChoices.FirstOrDefault(c => c.Value == id) : null;
        set
        {
            if (value is null || !TryItem(Command, out var id) || value.Value == id) return;
            switch (Command)
            {
                case GoToItem when value.Value is { } item:
                    Set(new GoToItem { ItemId = item });
                    break;
                case GoToSlide when Targets.Items.FirstOrDefault(i => i.ItemId == value.Value) is { Slides.Count: > 0 } item:
                    Set(new GoToSlide { Target = new SlideTarget(item.Slides[0].Value, item.ItemId) });
                    break;
            }
        }
    }

    /// <summary>Go to slide: this Show's slides, or those of the picked item.</summary>
    public IReadOnlyList<EditorChoice<Id<Slide>>> SlideChoices
    {
        get => slideChoices;
        private set => SetProperty(ref slideChoices, value);
    }

    public EditorChoice<Id<Slide>>? SelectedSlide
    {
        get => Command is GoToSlide go ? slideChoices.FirstOrDefault(c => c.Value == go.Target.SlideId) : null;
        set
        {
            if (value is not null && Command is GoToSlide go && value.Value != go.Target.SlideId)
                Set(go with { Target = go.Target with { SlideId = value.Value } });
        }
    }

    /// <summary>The Library's Timers, and this command's own name when the Library has no such Timer.</summary>
    public IReadOnlyList<string> TimerNames
    {
        get => timerNames;
        private set => SetProperty(ref timerNames, value);
    }

    public string? TimerName
    {
        get => TimerOf(Command);
        set
        {
            switch (Command)
            {
                case StartTimer start when value is not null && value != start.TimerName:
                    Set(new StartTimer { TimerName = value });
                    break;
                case StopTimer stop when value is not null && value != stop.TimerName:
                    Set(new StopTimer { TimerName = value });
                    break;
            }
        }
    }

    public bool CanMoveUp => Index > 0;

    public bool CanMoveDown => Index < row.Action.Commands.Length - 1;

    public void Remove() => row.Apply(ActionEditing.RemoveCommand(List.Current, row.Index, Index));

    public void MoveUp() => row.Apply(ActionEditing.MoveCommand(List.Current, row.Index, Index, Index - 1));

    public void MoveDown() => row.Apply(ActionEditing.MoveCommand(List.Current, row.Index, Index, Index + 1));

    internal void Update()
    {
        var command = Command;
        Replace(ref itemChoices, ItemChoicesFor(command), nameof(ItemChoices));
        Replace(ref slideChoices, SlideChoicesFor(command), nameof(SlideChoices));
        var names = Targets.TimerNames;
        Replace(ref timerNames, TimerOf(command) is { } name && !names.Contains(name) ? [.. names, name] : names, nameof(TimerNames));
        foreach (var property in new[]
                 {
                     nameof(Kind), nameof(IsGoToSlide), nameof(PicksItem), nameof(PicksTimer), nameof(SelectedItem), nameof(SelectedSlide),
                     nameof(TimerName), nameof(CanMoveUp), nameof(CanMoveDown),
                 })
        {
            OnPropertyChanged(property);
        }
    }

    private void Set(Command command) => row.Apply(ActionEditing.SetCommand(List.Current, row.Index, Index, command));

    /// <summary>The item a Go to item or Go to slide points at (null: "within this Show", decision 3). False for other commands.</summary>
    private static bool TryItem(Command command, out Id<ServiceItem>? id)
    {
        id = command switch
        {
            GoToItem go => go.ItemId,
            GoToSlide go => go.Target.ItemId,
            _ => null,
        };
        return command is GoToItem or GoToSlide;
    }

    private static string? TimerOf(Command command) => command switch
    {
        StartTimer start => start.TimerName,
        StopTimer stop => stop.TimerName,
        _ => null,
    };

    private IReadOnlyList<EditorChoice<Id<ServiceItem>?>> ItemChoicesFor(Command command)
    {
        if (!Targets.InService || !TryItem(command, out var id)) return [];
        var items = command is GoToSlide ? Targets.Items.Where(i => i.Slides.Count > 0) : Targets.Items;
        List<EditorChoice<Id<ServiceItem>?>> choices = [.. items.Select(i => new EditorChoice<Id<ServiceItem>?>(i.ItemId, i.Name))];
        if (id is null) choices.Insert(0, new(null, List.Level == ActionLevel.ServiceItem ? "This Show" : "Current Show"));
        else if (choices.All(c => c.Value != id)) choices.Add(new(id, MissingItem));
        return choices;
    }

    private IReadOnlyList<EditorChoice<Id<Slide>>> SlideChoicesFor(Command command)
    {
        if (command is not GoToSlide { Target: var target }) return [];
        var item = target.ItemId ?? List.OwnerItem;
        var slides = !Targets.InService
            ? Targets.Slides
            : Targets.Items.FirstOrDefault(i => i.ItemId == item)?.Slides
              ?? Targets.Items.SelectMany(i => i.Slides).Where(s => s.Value == target.SlideId).Take(1).ToList(); // Service level, current item
        return slides.Any(s => s.Value == target.SlideId) ? slides : [.. slides, new(target.SlideId, MissingSlide)];
    }

    /// <summary>A new list only when it differs: a new list resets the drop-down.</summary>
    private void Replace<T>(ref IReadOnlyList<T> field, IReadOnlyList<T> value, string name)
    {
        if (field.SequenceEqual(value)) return;
        field = value;
        OnPropertyChanged(name);
    }
}
