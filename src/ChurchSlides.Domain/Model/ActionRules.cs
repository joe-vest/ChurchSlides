using System.Collections.Immutable;

namespace ChurchSlides.Domain.Model;

/// <summary>Where an Action can live (ACT-002).</summary>
public enum ActionLevel { Slide, Show, ServiceItem, Service, ServiceTemplate }

public static class ActionRules
{
    /// <summary>Every trigger in the editor's order; a Timer trigger carries no name yet.</summary>
    private static readonly ImmutableArray<ActionTrigger> AllTriggers =
    [
        new ServiceStarted(), new ShowStarted(), new ShowEnded(), new SlideDisplayed(), new SlideEnded(), new TimerExpired(), new AudioEnded(),
    ];

    /// <summary>Every command in the editor's order; targets are empty and Timer names blank until picked.</summary>
    private static readonly ImmutableArray<Command> AllCommands =
    [
        new NextSlide(), new PreviousSlide(), new NextItem(), new PreviousItem(),
        new GoToSlide { Target = new SlideTarget(default) }, new GoToItem(),
        new StartAudio(), new StopAudio(), new Clear(), new Black(), new Logo(), new Normal(), new StartTimer(), new StopTimer(),
    ];

    /// <summary>Whether an Action with this trigger may be defined at this level (ACT-010..016).</summary>
    public static bool IsAllowed(ActionTrigger trigger, ActionLevel level) => trigger switch
    {
        ServiceStarted => level is ActionLevel.Service or ActionLevel.ServiceTemplate,
        ShowStarted or ShowEnded => level is ActionLevel.Show or ActionLevel.ServiceItem,
        SlideDisplayed or SlideEnded => level is ActionLevel.Slide or ActionLevel.ServiceItem,
        TimerExpired => level is ActionLevel.Slide or ActionLevel.Service or ActionLevel.ServiceTemplate,
        AudioEnded => level is ActionLevel.Show,
        _ => false,
    };

    /// <summary>The triggers the editor offers at a level: exactly those <see cref="IsAllowed"/> accepts (C5.2 decision 10).</summary>
    public static ImmutableArray<ActionTrigger> TriggersFor(ActionLevel level) => [.. AllTriggers.Where(t => IsAllowed(t, level))];

    /// <summary>
    /// The commands the editor offers at a level (C5.2 decision 11): Go to item only on a Service or its items, since a
    /// Show doesn't know the Service's items. Everything else everywhere.
    /// </summary>
    public static ImmutableArray<Command> CommandsFor(ActionLevel level) =>
        [.. AllCommands.Where(c => c is not GoToItem || level is ActionLevel.ServiceItem or ActionLevel.Service or ActionLevel.ServiceTemplate)];

    /// <summary>Whether two triggers or commands are the same kind, whatever their name or target.</summary>
    public static bool SameKind(object a, object b) => a.GetType() == b.GetType();
}
