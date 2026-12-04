using System.Windows;
using ChurchSlides.App.Editing;

namespace ChurchSlides.App;

/// <summary>The Home screen's questions (C5.2h). The window shows a dialog; tests answer from a fake.</summary>
public interface IOperatorPrompts
{
    /// <summary>Closing the app while Live (MODE-007): true for Close, false for Cancel (the default).</summary>
    bool ConfirmCloseWhileLive();
}

/// <summary>The Home screen's questions as small dialogs over it (<paramref name="owner"/>: the view-model exists before its window).</summary>
public sealed class OperatorPrompts(Func<Window?> owner) : IOperatorPrompts
{
    /// <summary>Cancel is the default and Esc cancels: the safe answer keeps presenting.</summary>
    public bool ConfirmCloseWhileLive() =>
        PromptDialog.Show(owner(), "ChurchSlides is Live. Closing ends Live and closes the Output, so the projector shows the computer's desktop.",
            ["Close", "Cancel"], withText: false, defaultButton: 1).Index == 0;
}
