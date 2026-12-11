using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.Rendering.Tests;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The real draft question, answered with a key, the × and a button (C11.2 decision 1).</summary>
public sealed class PromptDialogTests
{
    /// <summary>Asks the question on an STA thread and answers it once the dialog is up. True restores the draft, false discards it.</summary>
    private static bool AskRestoreDraft(Action<Window> answer) => Sta.Run(() =>
    {
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            var dialog = PresentationSource.CurrentSources.OfType<PresentationSource>()
                .Where(s => s.Dispatcher == Dispatcher.CurrentDispatcher).Select(s => s.RootVisual).OfType<Window>().Single();
            try
            {
                answer(dialog);
            }
            finally
            {
                if (dialog.IsVisible) dialog.Close(); // an unanswered dialog would hang the test
            }
        });
        return new WindowPrompts(null).AskRestoreDraft("Amazing Grace", stale: false);
    });

    private static List<Button> Buttons(Window dialog) =>
        [.. ((Panel)dialog.Content).Children.OfType<StackPanel>().Single().Children.OfType<Button>()];

    [Fact]
    public void SAFE_001_Esc_on_the_draft_question_closes_it_and_keeps_the_draft()
    {
        var closedByEsc = false;
        var cancelButtons = -1;

        var restore = AskRestoreDraft(dialog =>
        {
            cancelButtons = Buttons(dialog).Count(b => b.IsCancel); // WPF clicks a cancel button on Esc
            dialog.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(dialog)!, 0, Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
            closedByEsc = !dialog.IsVisible;
        });

        Assert.Equal(0, cancelButtons);
        Assert.True(closedByEsc);
        Assert.True(restore);
    }

    [Fact]
    public void SAFE_001_closing_the_draft_question_keeps_the_draft() =>
        Assert.True(AskRestoreDraft(dialog => dialog.Close()));

    [Theory]
    [InlineData("Restore draft", true)]
    [InlineData("Discard draft", false)]
    public void SAFE_001_the_buttons_of_the_draft_question_restore_and_discard(string button, bool restore) =>
        Assert.Equal(restore, AskRestoreDraft(dialog =>
            Buttons(dialog).Single(b => (string)b.Content == button).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent))));
}
