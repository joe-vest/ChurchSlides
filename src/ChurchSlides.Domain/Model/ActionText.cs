namespace ChurchSlides.Domain.Model;

/// <summary>The English names of triggers and commands, shared by the Action editor and the pending indicator (ACT-043).</summary>
public static class ActionText
{
    public static string Name(ActionTrigger trigger) => trigger switch
    {
        ServiceStarted => "Service started",
        ShowStarted => "Show started",
        ShowEnded => "Show ended",
        SlideDisplayed => "Slide displayed",
        SlideEnded => "Slide ended",
        TimerExpired => "Timer expired",
        AudioEnded => "Audio ended",
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger.GetType().Name, "Unknown trigger."),
    };

    public static string Name(Command command) => command switch
    {
        NextSlide => "Next slide",
        PreviousSlide => "Previous slide",
        NextItem => "Next Show",
        PreviousItem => "Previous Show",
        GoToSlide => "Go to slide",
        GoToItem => "Go to Show",
        StartAudio => "Start audio",
        StopAudio => "Stop audio",
        Clear => "Clear",
        Black => "Black",
        Logo => "Logo",
        Normal => "Normal",
        StartTimer => "Start Timer",
        StopTimer => "Stop Timer",
        _ => throw new ArgumentOutOfRangeException(nameof(command), command.GetType().Name, "Unknown command."),
    };
}
