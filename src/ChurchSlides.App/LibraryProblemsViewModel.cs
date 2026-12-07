using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.App;

/// <summary>A file in the Library folder that isn't loaded: its path from the Library folder and why (LIB-009).</summary>
public sealed record LibraryProblemRow(string FullPath, string RelativePath, string Message);

/// <summary>
/// Home's Library problems panel (LIB-009, C9.1 decision 6): read-only rows with <b>Show in folder</b>, and the toolbar
/// button's count. Nothing here deletes, renames or merges. <see cref="Refresh"/> follows the watcher.
/// </summary>
public sealed class LibraryProblemsViewModel : ObservableObject
{
    private readonly Func<IReadOnlyList<LibraryProblem>> problems;
    private readonly string root;
    private IReadOnlyList<LibraryProblemRow> rows = [];

    public LibraryProblemsViewModel(Func<IReadOnlyList<LibraryProblem>> problems, string root)
    {
        this.problems = problems;
        this.root = root;
        ShowInFolderCommand = new RelayCommand<LibraryProblemRow>(row =>
        {
            if (row is not null)
                ShowInFolderRequested?.Invoke(row.FullPath);
        });
        Refresh();
    }

    /// <summary>The file's full path: the app opens Explorer with it selected.</summary>
    public event Action<string>? ShowInFolderRequested;

    public IRelayCommand<LibraryProblemRow> ShowInFolderCommand { get; }

    public IReadOnlyList<LibraryProblemRow> Rows
    {
        get => rows;
        private set
        {
            if (!SetProperty(ref rows, value))
                return;
            OnPropertyChanged(nameof(HasProblems));
            OnPropertyChanged(nameof(ButtonLabel));
        }
    }

    /// <summary>The toolbar button shows only while there are problems.</summary>
    public bool HasProblems => rows.Count > 0;

    /// <summary>"Library problems (3)".</summary>
    public string ButtonLabel => $"Library problems ({rows.Count})";

    /// <summary>Reads the monitor's list again.</summary>
    public void Refresh() =>
        Rows = [.. problems().Select(p => new LibraryProblemRow(p.Path, Path.GetRelativePath(root, p.Path), p.Message))];
}
