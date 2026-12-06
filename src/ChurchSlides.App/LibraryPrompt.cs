using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

/// <summary>
/// Finds the Library folder at startup (LIB-010). A missing or unset folder asks: Choose folder, Create sample Library
/// (decision 4) or Exit. Never crashes on a bad folder.
/// </summary>
internal sealed class LibraryPrompt : Window
{
    private readonly string bibleCacheFolder;
    private string? folder;

    private LibraryPrompt(string message, string bibleCacheFolder)
    {
        this.bibleCacheFolder = bibleCacheFolder;
        Title = "ChurchSlides";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(Button("Choose folder...", ChooseFolder));
        buttons.Children.Add(Button("Create sample Library...", CreateSample));
        buttons.Children.Add(Button("Exit", Close));
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 420, Margin = new Thickness(0, 0, 0, 16) });
        panel.Children.Add(buttons);
        Content = panel;
    }

    /// <summary>
    /// The Library folder to open, or null to exit. A newly chosen folder is saved to local settings. A sample Library's
    /// Bible is indexed into <paramref name="bibleCacheFolder"/>.
    /// </summary>
    public static string? Resolve(ILocalSettingsStore store, FileLog log, string bibleCacheFolder)
    {
        var settings = store.Load();
        if (settings.LibraryPath is { } path && Directory.Exists(path))
            return path;

        var prompt = new LibraryPrompt(settings.LibraryPath is null
            ? "Choose the Library folder: the folder that holds your Shows, Services and Templates. Or create a sample Library to try ChurchSlides."
            : $"The Library folder can't be found:\n{settings.LibraryPath}\n\nChoose another folder, or create a sample Library.", bibleCacheFolder);
        prompt.ShowDialog();
        if (prompt.folder is null)
            return null;

        var saved = store.Save(settings with { LibraryPath = prompt.folder });
        if (saved.Outcome != SaveOutcome.Saved)
            log.Write($"Couldn't save the Library folder to local settings: {saved.Outcome} {saved.Error}");
        return prompt.folder;
    }

    private static Button Button(string text, Action click)
    {
        var button = new Button { Content = text, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        button.Click += (_, _) => click();
        return button;
    }

    private void ChooseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose the Library folder" };
        if (dialog.ShowDialog(this) != true)
            return;
        folder = dialog.FolderName;
        Close();
    }

    private void CreateSample()
    {
        var dialog = new OpenFolderDialog { Title = "Choose an empty folder for the sample Library" };
        if (dialog.ShowDialog(this) != true)
            return;
        var problems = SampleSetup.Write(new FolderLibrary(dialog.FolderName), bibleCacheFolder);
        if (problems.Count > 0)
            MessageBox.Show(this, "Some sample files weren't written:\n" + string.Join("\n", problems), "ChurchSlides");
        folder = dialog.FolderName;
        Close();
    }
}
