using ChurchSlides.Storage.Samples;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ChurchSlides.Domain.Time;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.App.Tests;

/// <summary>Home's Library problems panel (LIB-009, C9.1 decision 6).</summary>
public sealed class LibraryProblemsTests : IDisposable
{
    private static readonly DisplayInfo OneDisplay = new(@"\.\DISPLAY1", new PixelRect(0, 0, 640, 400), IsPrimary: true, RefreshHz: 60);

    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-problems-" + Guid.NewGuid().ToString("N"));
    private string LibraryFolder => Path.Combine(root, "Library");
    private string LocalFolder => Path.Combine(root, "Local");

    public LibraryProblemsTests() => Assert.Empty(SampleSetup.Write(new FolderLibrary(LibraryFolder), Path.Combine(LocalFolder, "cache", "bibles"), SampleLibrary.Write));

    public void Dispose()
    {
        for (var attempt = 0; attempt < 20 && Directory.Exists(root); attempt++)
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
        }
    }

    private sealed class NoPrompts : IOperatorPrompts
    {
        public bool ConfirmCloseWhileLive() => false;
    }

    private void WithViewModel(Action<OperatorViewModel, Composition> test) => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var log = new FileLog(Path.Combine(LocalFolder, "logs", "app.log"));
        using var composition = new Composition(new LocalDataPaths(LocalFolder), LibraryFolder, new SystemClock(), [OneDisplay], log);
        using var vm = new OperatorViewModel(composition, log, new NoPrompts());
        test(vm, composition);
    });

    /// <summary>A sync tool's copy of the first Show file, as the watcher would report it.</summary>
    private static string AddConflictCopy(Composition composition)
    {
        var show = Directory.GetFiles(Path.Combine(composition.Library.Layout.Root, "shows"), "*.json")[0];
        var copy = Path.Combine(Path.GetDirectoryName(show)!, Path.GetFileNameWithoutExtension(show) + " (1).json");
        File.Copy(show, copy);
        composition.ApplyLibraryUpdate(composition.Library.Monitor.Apply([copy]));
        return copy;
    }

    [Fact]
    public void LIB_009_button_shows_count_and_hides_with_no_problems()
    {
        var list = new List<LibraryProblem>();
        var model = new LibraryProblemsViewModel(() => [.. list], @"C:\Library");
        Assert.False(model.HasProblems);

        list.Add(new(@"C:\Library\shows\a (1).json", ProblemKind.ConflictCopy, "a (1).json looks like a sync conflict copy. It is not loaded."));
        list.Add(new(@"C:\Library\shows\b.json", ProblemKind.UnexpectedFile, "b.json is not named after an Id. It is not loaded."));
        list.Add(new(@"C:\Library\bibles\x.json", ProblemKind.Unreadable, "x.json can't be read."));
        model.Refresh();

        Assert.True(model.HasProblems);
        Assert.Equal("Library problems (3)", model.ButtonLabel);

        list.Clear();
        model.Refresh();
        Assert.False(model.HasProblems);
    }

    [Fact]
    public void LIB_009_rows_have_relative_path_and_message()
    {
        var problem = new LibraryProblem(@"C:\Library\shows\a (1).json", ProblemKind.ConflictCopy, "a (1).json looks like a sync conflict copy. It is not loaded.");
        var model = new LibraryProblemsViewModel(() => [problem], @"C:\Library");
        string? shown = null;
        model.ShowInFolderRequested += path => shown = path;

        var row = Assert.Single(model.Rows);
        Assert.Equal(@"shows\a (1).json", row.RelativePath);
        Assert.Equal(problem.Message, row.Message);

        model.ShowInFolderCommand.Execute(row);
        Assert.Equal(problem.Path, shown); // read-only: Show in folder is the only thing a row does
    }

    [Fact]
    public void LIB_009_problems_follow_watcher_updates() => WithViewModel((vm, composition) =>
    {
        Assert.False(vm.Problems.HasProblems);

        var copy = AddConflictCopy(composition);
        Assert.Equal("Library problems (1)", vm.Problems.ButtonLabel);
        Assert.Equal(Path.GetRelativePath(LibraryFolder, copy), Assert.Single(vm.Problems.Rows).RelativePath);
        vm.IsProblemsOpen = true;

        File.Delete(copy);
        composition.ApplyLibraryUpdate(composition.Library.Monitor.Apply([copy]));
        Assert.False(vm.Problems.HasProblems);
        Assert.False(vm.IsProblemsOpen); // the panel goes with its button
    });

    [Fact]
    public void LIB_009_opening_the_panel_closes_the_check_panel() => WithViewModel((vm, composition) =>
    {
        AddConflictCopy(composition);
        vm.CheckCommand.Execute(null);
        Assert.True(vm.IsCheckOpen);

        vm.ProblemsCommand.Execute(null);
        Assert.True(vm.IsProblemsOpen);
        Assert.False(vm.IsCheckOpen);

        vm.CheckCommand.Execute(null);
        Assert.True(vm.IsCheckOpen);
        Assert.False(vm.IsProblemsOpen);

        vm.ProblemsCommand.Execute(null);
        vm.ProblemsCommand.Execute(null);
        Assert.False(vm.IsProblemsOpen); // pressed again, it closes
    });

    [Fact]
    public void LIB_009_the_window_shows_the_button_and_the_panel_rows() => WithViewModel((vm, composition) =>
    {
        var window = new MainWindow(vm, new SystemReadout(composition.Frames), composition.CurrentPreview, composition.NextPreview)
        {
            Left = -20000,
            Top = -20000,
            WindowState = WindowState.Normal,
            ShowActivated = false,
        };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);
        var button = (Button)window.FindName("ProblemsButton");
        var panel = (FrameworkElement)window.FindName("ProblemsPanel");
        var rows = (ItemsControl)window.FindName("ProblemRows");
        Assert.Equal(Visibility.Collapsed, button.Visibility);

        AddConflictCopy(composition);
        vm.ProblemsCommand.Execute(null);
        Dispatching.For(20);

        Assert.Equal(Visibility.Visible, button.Visibility);
        Assert.Equal("Library problems (1)", button.Content);
        Assert.Equal(Visibility.Visible, panel.Visibility);
        Assert.Equal(Visibility.Collapsed, ((FrameworkElement)window.FindName("CheckPanel")).Visibility);
        Assert.Single(rows.Items);
        window.Close();
    });
}
