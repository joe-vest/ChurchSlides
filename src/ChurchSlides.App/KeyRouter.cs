using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ChurchSlides.App;

/// <summary>
/// One <c>PreviewKeyDown</c> handler on the operator and Output windows, so hotkeys work whichever has focus and
/// before any control sees them (LIVE-021, C2.2 decision 10). Skipped while a text field or an open drop-down has focus.
/// </summary>
public static class KeyRouter
{
    public static void Attach(Window window, Action<Hotkey> press) => window.PreviewKeyDown += (_, e) =>
    {
        if (HotkeyMap.For(e.Key, Keyboard.Modifiers, InTextInput()) is not { } hotkey)
            return;
        e.Handled = true; // Space doesn't click the focused button, arrows don't scroll the list
        press(hotkey);
    };

    private static bool InTextInput() => Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBoxItem;
}
