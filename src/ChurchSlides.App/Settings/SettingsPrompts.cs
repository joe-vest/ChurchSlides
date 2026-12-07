using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ChurchSlides.Domain.Model;
using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Settings;

/// <summary>The Settings window's questions and file pickers (C2.6b). The window shows dialogs; tests answer from queues.</summary>
public interface ISettingsPrompts
{
    /// <summary>Closing with changes: Save, Discard or Cancel (decision 2).</summary>
    CloseChoice AskSaveChanges(string title);

    /// <summary>True when the operator pressed <paramref name="action"/>.</summary>
    bool Confirm(string message, string action);

    /// <summary>library.json changed on another computer (decision 7): true for Reload (drop ours), false for Cancel.</summary>
    bool AskReload();

    /// <summary>
    /// A new Library folder was saved (decision 11): true for Restart now. With <paramref name="canRestartNow"/> false
    /// (presenting), only Later is offered and the answer is false.
    /// </summary>
    bool AskRestart(bool canRestartNow);

    /// <summary>Logo Choose…: a PNG, JPEG or BMP file (decision 6). Null when cancelled.</summary>
    string? ChooseImage();

    /// <summary>Choose another folder… (LIB-010). Null when cancelled.</summary>
    string? ChooseFolder();

    /// <summary>CCLI report Export CSV… (CCLI-020): where to save. Null when cancelled.</summary>
    string? ChooseCsvFile(string defaultName);

    /// <summary>Variables tab Add… (VAR-009): a new name. Null when cancelled.</summary>
    string? AskVariableName();

    /// <summary>Timers tab Add Timer… (TMR-001): a new name. Null when cancelled.</summary>
    string? AskTimerName();

    /// <summary>Settings ▸ Bibles Import… (SCR-001): a Zefania XML file. Null when cancelled.</summary>
    string? ChooseBibleFile();

    /// <summary>Import… and Edit… (SCR-004): a Bible's name and abbreviation, preset. Null when cancelled.</summary>
    BibleNames? AskBibleNames(string heading, string name, string abbreviation);

    void ShowError(string message);

    /// <summary>Information with an OK button, such as the phone remote's first-time note (REM-010).</summary>
    void ShowNote(string message);
}

/// <summary>The Settings questions as small dialogs over <see cref="WindowPrompts.Owner"/>.</summary>
public sealed class SettingsPrompts(Window? owner) : WindowPrompts(owner), ISettingsPrompts
{
    public bool Confirm(string message, string action) => Choose(message, action, "Cancel") == 0;

    public bool AskReload() =>
        Choose(
            "The Library settings were changed on another computer.\n\nReload shows their settings and drops your changes.",
            "Reload", "Cancel") == 0;

    public bool AskRestart(bool canRestartNow)
    {
        if (canRestartNow)
            return Choose("ChurchSlides restarts to open the new Library. Restart now?", "Restart now", "Later") == 0;
        Choose("ChurchSlides restarts to open the new Library. Stop presenting first, then restart ChurchSlides.", "Later");
        return false;
    }

    public void ShowNote(string message) => Choose(message, "OK");

    public override string? ChooseImage() => OpenImage("Choose the logo");

    public string? AskVariableName() =>
        PromptDialog.Show(Owner, "Variable name (letters, digits and _, no spaces):", ["Add", "Cancel"], withText: true).Text;

    public string? AskTimerName() =>
        PromptDialog.Show(Owner, "Timer name (letters, digits and _, no spaces):", ["Add", "Cancel"], withText: true).Text;

    public string? ChooseCsvFile(string defaultName)
    {
        var dialog = new SaveFileDialog { Title = "Export the CCLI report", FileName = defaultName, DefaultExt = ".csv", Filter = "CSV files (*.csv)|*.csv" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string? ChooseBibleFile()
    {
        var dialog = new OpenFileDialog { Title = "Import a Bible", Filter = "Zefania XML Bibles (*.xml)|*.xml" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    /// <summary>A small dialog with the two boxes; Enter presses the first button.</summary>
    public BibleNames? AskBibleNames(string heading, string name, string abbreviation)
    {
        var nameBox = new TextBox { Text = name, MinWidth = 280, Margin = new Thickness(0, 2, 0, 10) };
        var abbreviationBox = new TextBox { Text = abbreviation, Width = 120, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 12) };
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = "Name" });
        panel.Children.Add(nameBox);
        panel.Children.Add(new TextBlock { Text = $"Abbreviation, shown on the reference line (at most {Bible.MaxAbbreviationLength} characters)" });
        panel.Children.Add(abbreviationBox);

        var dialog = new Window
        {
            Title = heading,
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Owner = Owner is { IsLoaded: true } ? Owner : null,
        };
        var ok = new Button { Content = heading.StartsWith("Import", StringComparison.Ordinal) ? "Import" : "Save", MinWidth = 90, IsDefault = true, Margin = new Thickness(6, 0, 0, 0) };
        var cancel = new Button { Content = "Cancel", MinWidth = 90, IsCancel = true, Margin = new Thickness(6, 0, 0, 0) };
        ok.Click += (_, _) => dialog.DialogResult = true;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        dialog.Loaded += (_, _) =>
        {
            nameBox.Focus();
            nameBox.SelectAll();
        };
        return dialog.ShowDialog() == true ? new BibleNames(nameBox.Text, abbreviationBox.Text) : null;
    }

    public string? ChooseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose the Library folder" };
        return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
    }
}
