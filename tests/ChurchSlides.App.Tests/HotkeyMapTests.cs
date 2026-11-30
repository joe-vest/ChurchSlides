using System.Windows.Input;

namespace ChurchSlides.App.Tests;

public sealed class HotkeyMapTests
{
    [Theory]
    [InlineData(Key.Right, Hotkey.Next)]
    [InlineData(Key.Down, Hotkey.Next)]
    [InlineData(Key.PageDown, Hotkey.Next)]
    [InlineData(Key.Space, Hotkey.Next)]
    [InlineData(Key.Left, Hotkey.Previous)]
    [InlineData(Key.Up, Hotkey.Previous)]
    [InlineData(Key.PageUp, Hotkey.Previous)]
    [InlineData(Key.B, Hotkey.Black)]
    [InlineData(Key.OemPeriod, Hotkey.Black)]
    [InlineData(Key.L, Hotkey.Logo)]
    [InlineData(Key.Escape, Hotkey.Clear)]
    [InlineData(Key.C, Hotkey.Clear)]
    public void LIVE_020_default_hotkeys(Key key, Hotkey expected) =>
        Assert.Equal(expected, HotkeyMap.For(key, ModifierKeys.None, inTextField: false));

    [Theory]
    [InlineData(Key.PageDown, Hotkey.Next)]
    [InlineData(Key.PageUp, Hotkey.Previous)]
    [InlineData(Key.OemPeriod, Hotkey.Black)]
    [InlineData(Key.B, Hotkey.Black)]
    public void LIVE_022_clicker_keys_work_with_no_setup(Key key, Hotkey expected) =>
        Assert.Equal(expected, HotkeyMap.For(key, ModifierKeys.None, inTextField: false));

    [Fact]
    public void LIVE_020_period_on_the_number_pad_is_black_too() =>
        Assert.Equal(Hotkey.Black, HotkeyMap.For(Key.Decimal, ModifierKeys.None, inTextField: false));

    [Theory]
    [InlineData(ModifierKeys.Control)]
    [InlineData(ModifierKeys.Alt)]
    [InlineData(ModifierKeys.Shift)]
    [InlineData(ModifierKeys.Windows)]
    public void LIVE_020_a_key_with_a_modifier_is_not_a_hotkey(ModifierKeys modifiers)
    {
        Assert.Null(HotkeyMap.For(Key.C, modifiers, inTextField: false)); // Ctrl+C copies, it doesn't Clear
        Assert.Null(HotkeyMap.For(Key.Right, modifiers, inTextField: false));
    }

    [Theory]
    [InlineData(Key.B)]
    [InlineData(Key.C)]
    [InlineData(Key.L)]
    [InlineData(Key.Space)]
    [InlineData(Key.Right)]
    [InlineData(Key.OemPeriod)]
    public void LIVE_021_hotkeys_are_inactive_while_typing_in_a_text_field(Key key) =>
        Assert.Null(HotkeyMap.For(key, ModifierKeys.None, inTextField: true));

    [Theory]
    [InlineData(Key.A)]
    [InlineData(Key.Enter)]
    [InlineData(Key.F5)]
    [InlineData(Key.Tab)]
    public void Other_keys_are_not_hotkeys(Key key) =>
        Assert.Null(HotkeyMap.For(key, ModifierKeys.None, inTextField: false));
}
