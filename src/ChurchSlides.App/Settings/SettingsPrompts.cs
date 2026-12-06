using System.Windows;
using Microsoft.Win32;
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

    void ShowError(string message);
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

    public string? ChooseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose the Library folder" };
        return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
    }
}
