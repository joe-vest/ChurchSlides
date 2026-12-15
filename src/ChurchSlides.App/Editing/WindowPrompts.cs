using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace ChurchSlides.App.Editing;

/// <summary>The editor's questions as small dialogs over <see cref="Owner"/> (the editor window once it exists).</summary>
public class WindowPrompts(Window? owner) : IEditorPrompts
{
    public Window? Owner { get; set; } = owner;

    public CloseChoice AskSaveChanges(string title) =>
        Choose($"Save changes to \"{title}\"?", "Save", "Discard", "Cancel") switch
        {
            0 => CloseChoice.Save,
            1 => CloseChoice.Discard,
            _ => CloseChoice.Cancel,
        };

    public ConflictChoice AskChangedElsewhere(string title) =>
        Choose(
            $"\"{title}\" was changed elsewhere since you opened it.\n\n" +
            "Reload discards your changes and opens the other version. Save as copy keeps your changes as a copy.",
            "Reload", "Save as copy", "Cancel") switch
        {
            0 => ConflictChoice.Reload,
            1 => ConflictChoice.SaveAsCopy,
            _ => ConflictChoice.Cancel,
        };

    /// <summary>Closing the dialog, with Esc too, keeps the draft (the safe answer; C11.2 decision 1).</summary>
    public bool AskRestoreDraft(string title, bool stale) =>
        PromptDialog.Show(
            Owner,
            $"\"{title}\" has unsaved changes from an earlier session." + (stale ? " It was changed elsewhere since then." : ""),
            ["Restore draft", "Discard draft"], withText: false, escCloses: true).Index != 1;

    public string? AskName(string what) => PromptDialog.Show(Owner, $"{what} name (letters, digits and _, no spaces):", [$"Insert {what}", "Cancel"], withText: true).Text;

    public string? AskAutoAdvance(string seconds) =>
        PromptDialog.Show(Owner, "Go to the next slide after how many seconds?", ["Auto-advance", "Cancel"], withText: true, text: seconds).Text;

    public bool AskInsertScripture(InsertScriptureViewModel dialog) =>
        new InsertScriptureWindow(dialog) { Owner = Owner is { IsLoaded: true } ? Owner : null }.ShowDialog() == true;

    public bool AskDetachOnMove() => Choose("Detach this box from the Template?", "Detach", "Cancel") == 0;

    public virtual string? ChooseImage() => OpenImage("Choose the background image");

    public string? ChoosePicture() => OpenImage("Choose a picture");

    public string? ChooseAudio()
    {
        var dialog = new OpenFileDialog { Title = "Choose the audio file", Filter = "MP3 audio (*.mp3)|*.mp3" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    /// <summary>A PNG, JPEG or BMP file, or null when cancelled.</summary>
    protected string? OpenImage(string title)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public void ShowError(string message)
    {
        if (Owner is { } owner) MessageBox.Show(owner, message, "ChurchSlides");
        else MessageBox.Show(message, "ChurchSlides");
    }

    protected int Choose(string message, params string[] buttons) => PromptDialog.Show(Owner, message, buttons, withText: false).Index;
}

/// <summary>
/// A plain dialog: a message, an optional text field, an optional drop-down, an optional date and a row of buttons. The
/// first button is the default (or <c>defaultButton</c>), the last cancels (or none, with <c>escCloses</c>).
/// </summary>
internal static class PromptDialog
{
    /// <returns>
    /// The button pressed (-1 when closed) and, when the first button was pressed, the text (with <paramref name="withText"/>),
    /// the drop-down's index (with <paramref name="choices"/>) and the date (with <paramref name="date"/>).
    /// </returns>
    /// <param name="escCloses">Esc closes without an answer, as the × does, for a question whose last button isn't harmless.</param>
    public static (int Index, string? Text, int Choice, DateOnly? Date) Show(
        Window? owner, string message, string[] buttons, bool withText, string text = "", IReadOnlyList<string>? choices = null, int choice = -1,
        DateOnly? date = null, int defaultButton = 0, bool escCloses = false)
    {
        var chosen = -1;
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 440, Margin = new Thickness(0, 0, 0, 12) });
        var input = new TextBox { Margin = new Thickness(0, 0, 0, 12), MinWidth = 280, Text = text };
        if (withText) panel.Children.Add(input);
        var list = new ComboBox { Margin = new Thickness(0, 0, 0, 12), MinWidth = 280, ItemsSource = choices, SelectedIndex = choice };
        if (choices is not null) panel.Children.Add(list);
        var picker = new DatePicker { Margin = new Thickness(0, 0, 0, 12), MinWidth = 280, SelectedDate = date?.ToDateTime(TimeOnly.MinValue) };
        if (date is not null) panel.Children.Add(picker);

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var dialog = new Window
        {
            Title = "ChurchSlides",
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Owner = owner is { IsLoaded: true } ? owner : null,
        };
        for (var i = 0; i < buttons.Length; i++)
        {
            var index = i;
            var button = new Button
            {
                Content = buttons[i],
                MinWidth = 90,
                Padding = new Thickness(10, 3, 10, 3),
                Margin = new Thickness(6, 0, 0, 0),
                IsDefault = i == defaultButton,
                IsCancel = !escCloses && i == buttons.Length - 1 && buttons.Length > 1,
            };
            button.Click += (_, _) =>
            {
                chosen = index;
                dialog.Close();
            };
            row.Children.Add(button);
        }
        panel.Children.Add(row);
        if (escCloses)
        {
            dialog.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) dialog.Close();
            };
        }
        dialog.Loaded += (_, _) =>
        {
            if (withText)
            {
                Keyboard.Focus(input);
                input.SelectAll();
            }
            else if (choices is not null)
            {
                Keyboard.Focus(list);
            }
        };
        dialog.ShowDialog();
        var ok = chosen == 0;
        return (chosen, withText && ok ? input.Text : null, ok ? list.SelectedIndex : -1,
            ok && date is not null && picker.SelectedDate is { } picked ? DateOnly.FromDateTime(picked) : null);
    }
}
