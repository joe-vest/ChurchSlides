using System.Windows.Input;

namespace ChurchSlides.App;

/// <summary>What a hotkey does (LIVE-020). Next item, Go Live and Stop have buttons only (C2.2 decision 10).</summary>
public enum Hotkey { Next, Previous, Black, Clear, Logo }

/// <summary>
/// The default hotkeys (LIVE-020), which also cover clickers (Page Up/Down, <c>.</c>, B: LIVE-022). Pure, so it is
/// tested without windows. A key with any modifier isn't a hotkey (Ctrl+C copies, it doesn't Clear), and none work
/// while typing in a text field (LIVE-021). Configurable hotkeys are LIVE-023 (COULD).
/// </summary>
public static class HotkeyMap
{
    public static Hotkey? For(Key key, ModifierKeys modifiers, bool inTextField)
    {
        if (inTextField || modifiers != ModifierKeys.None)
            return null;
        return key switch
        {
            Key.Right or Key.Down or Key.PageDown or Key.Space => Hotkey.Next,
            Key.Left or Key.Up or Key.PageUp => Hotkey.Previous,
            Key.B or Key.OemPeriod or Key.Decimal => Hotkey.Black,
            Key.L => Hotkey.Logo,
            Key.Escape or Key.C => Hotkey.Clear,
            _ => null,
        };
    }
}
