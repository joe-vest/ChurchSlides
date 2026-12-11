using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Engine;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Settings;

/// <summary>
/// Clean up unused media (LIB-012, C10.6 decisions 5-10): the files under <c>media/</c> nothing uses, none ticked at
/// first, and Move to Recycle Bin for the ticked ones. Scans run off the UI thread; moving scans again first, keeps a file
/// that is used now, and carries on past a failure. Use on the UI thread.
/// </summary>
public sealed class UnusedMediaViewModel : ObservableObject
{
    public const string ScanningText = "Looking for unused media…";
    public const string MovingText = "Moving to the Recycle Bin…";
    public const string AllUsedText = "Every file in media is used.";
    public const string NoRecycleBinMessage = "This Library's drive has no Recycle Bin, so ChurchSlides won't delete from it.";
    public const string OtherComputersText =
        "Moved files go to this computer's Recycle Bin. When the Library syncs, the other computers lose them too. "
        + "Unsaved changes on other computers can't be seen here.";

    private const string MediaPrefix = "media/";

    private readonly Func<MediaScan> scan;
    private readonly string libraryRoot;
    private readonly IRecycleBin recycleBin;
    private readonly Action<string> log;
    private readonly Func<Action, Task> background;
    private readonly bool hasRecycleBin;
    private IReadOnlyList<UnusedMediaRow> rows = [];
    private string? busyText;
    private string? unreadableText;
    private string? emptyText;
    private string? note;

    /// <param name="scan">Finds the unused media (<see cref="UnusedMedia.Find"/>); called off the UI thread.</param>
    /// <param name="background">Runs work off the UI thread; <see cref="Task.Run(Action)"/> when null.</param>
    public UnusedMediaViewModel(Func<MediaScan> scan, string libraryRoot, IRecycleBin recycleBin, Action<string> log, Func<Action, Task>? background = null)
    {
        this.scan = scan;
        this.libraryRoot = libraryRoot;
        this.recycleBin = recycleBin;
        this.log = log;
        this.background = background ?? Task.Run;
        hasRecycleBin = recycleBin.IsAvailableFor(libraryRoot);
        TickAllCommand = new RelayCommand(() => TickAll(true));
        TickNoneCommand = new RelayCommand(() => TickAll(false));
        MoveCommand = new AsyncRelayCommand(MoveAsync, () => hasRecycleBin && !IsBusy && rows.Any(r => r.IsTicked));
    }

    public IRelayCommand TickAllCommand { get; }
    public IRelayCommand TickNoneCommand { get; }

    /// <summary>Move to Recycle Bin: greyed with nothing ticked, while busy, and on a drive without a Recycle Bin.</summary>
    public IAsyncRelayCommand MoveCommand { get; }

    /// <summary>The unused files, by name.</summary>
    public IReadOnlyList<UnusedMediaRow> Rows
    {
        get => rows;
        private set
        {
            if (SetProperty(ref rows, value)) Ticked();
        }
    }

    public bool IsBusy => busyText is not null;

    /// <summary>"Looking for unused media…" or "Moving to the Recycle Bin…"; null when idle.</summary>
    public string? BusyText
    {
        get => busyText;
        private set
        {
            if (!SetProperty(ref busyText, value)) return;
            OnPropertyChanged(nameof(IsBusy));
            MoveCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Some files can't be read, so there is no list (decision 3).</summary>
    public string? UnreadableText
    {
        get => unreadableText;
        private set => SetProperty(ref unreadableText, value);
    }

    /// <summary>"Every file in media is used." after a scan that found nothing unused.</summary>
    public string? EmptyText
    {
        get => emptyText;
        private set => SetProperty(ref emptyText, value);
    }

    /// <summary>What the last move did, one line each.</summary>
    public string? Note
    {
        get => note;
        private set => SetProperty(ref note, value);
    }

    /// <summary>Why Move is greyed on this drive, or null.</summary>
    public string? NoRecycleBinText => hasRecycleBin ? null : NoRecycleBinMessage;

    /// <summary>"2 files, 2.8 MB selected".</summary>
    public string TickedText
    {
        get
        {
            var ticked = rows.Where(r => r.IsTicked).ToList();
            return ticked.Count == 0 ? "0 files selected" : $"{Files(ticked.Count)}, {Size(ticked.Sum(r => r.Bytes))} selected";
        }
    }

    /// <summary>The first scan, when the window opens.</summary>
    public async Task ScanAsync()
    {
        BusyText = ScanningText;
        try
        {
            if (await RunScan() is { } found) Show(found);
        }
        finally
        {
            BusyText = null;
        }
    }

    /// <summary>"300 KB" under a megabyte, "2.5 MB" from one.</summary>
    public static string Size(long bytes) => bytes < Megabyte
        ? string.Create(CultureInfo.InvariantCulture, $"{Math.Ceiling(bytes / 1024.0):0} KB")
        : string.Create(CultureInfo.InvariantCulture, $"{bytes / (double)Megabyte:0.0} MB");

    private const long Megabyte = 1024 * 1024;

    private static string Files(int count) => count == 1 ? "1 file" : $"{count} files";

    /// <summary>Null when the disk refused: the list gives way to the reason.</summary>
    private async Task<MediaScan?> RunScan()
    {
        MediaScan? found = null;
        var watch = Stopwatch.StartNew();
        try
        {
            await background(() => found = scan());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"Unused media: the scan failed: {e.Message}");
            Rows = [];
            EmptyText = null;
            UnreadableText = $"ChurchSlides can't look through the Library: {e.Message}";
            return null;
        }
        log(found!.Unreadable.Count > 0
            ? $"Unused media: {found.Unreadable.Count} files can't be read: {string.Join(", ", found.Unreadable)}"
            : $"Unused media: {found.MediaCount} files in media, {found.Unused.Count} unused, in {watch.ElapsedMilliseconds} ms");
        return found;
    }

    private void Show(MediaScan found)
    {
        UnreadableText = found.Unreadable.Count == 0
            ? null
            : $"{Files(found.Unreadable.Count)} can't be read, so ChurchSlides can't tell which media they use: "
                + $"{string.Join(", ", found.Unreadable)}. See Library problems on Home.";
        EmptyText = found.Unreadable.Count == 0 && found.Unused.Count == 0 ? AllUsedText : null;
        Rows = [.. found.Unused.OrderBy(f => f.Path.Value, StringComparer.OrdinalIgnoreCase).Select(f => new UnusedMediaRow(f, NameOf(f.Path), Ticked))];
    }

    private static string NameOf(LibraryRelativePath path) =>
        path.Value.StartsWith(MediaPrefix, StringComparison.OrdinalIgnoreCase) ? path.Value[MediaPrefix.Length..] : path.Value;

    private void TickAll(bool ticked)
    {
        foreach (var row in rows) row.IsTicked = ticked;
    }

    private void Ticked()
    {
        OnPropertyChanged(nameof(TickedText));
        MoveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Scans again, keeps a ticked file that is used now, moves the rest one by one (a failure is collected and the rest
    /// carry on), then scans again and says what happened (decision 7).
    /// </summary>
    private async Task MoveAsync()
    {
        var ticked = rows.Where(r => r.IsTicked).ToList();
        BusyText = MovingText;
        Note = null;
        try
        {
            if (await RunScan() is not { } fresh) return;
            if (fresh.Unreadable.Count > 0)
            {
                Show(fresh);
                return;
            }

            var stillUnused = fresh.Unused.Select(f => f.Path.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var moved = new List<UnusedMediaRow>();
            var failed = new List<string>();
            var kept = new List<string>();
            foreach (var row in ticked)
            {
                if (!stillUnused.Contains(row.Path.Value))
                {
                    kept.Add($"Kept {row.Name}: it's used now.");
                    log($"Unused media: kept {row.Path.Value}, it's used now");
                }
                else if (recycleBin.Move(row.Path.ResolveUnder(libraryRoot)) is { } reason)
                {
                    failed.Add($"Couldn't move {row.Name}: {reason}");
                    log($"Unused media: couldn't move {row.Path.Value}: {reason}");
                }
                else
                {
                    moved.Add(row);
                    log($"Unused media: moved {row.Path.Value} to the Recycle Bin");
                }
            }

            string[] summary = moved.Count > 0 ? [$"Moved {Files(moved.Count)} ({Size(moved.Sum(r => r.Bytes))}) to the Recycle Bin."] : [];
            if (await RunScan() is { } after) Show(after);
            Note = string.Join("\n", [.. summary, .. failed, .. kept]);
        }
        finally
        {
            BusyText = null;
        }
    }
}

/// <summary>One unused file: tick box, Name (inside <c>media/</c>), Size and Type (the extension in capitals).</summary>
public sealed class UnusedMediaRow(MediaFileInfo file, string name, Action ticked) : ObservableObject
{
    private bool isTicked;

    public LibraryRelativePath Path => file.Path;
    public long Bytes => file.Bytes;
    public string Name => name;
    public string Size => UnusedMediaViewModel.Size(file.Bytes);
    public string Type => System.IO.Path.GetExtension(name).TrimStart('.').ToUpperInvariant();

    public bool IsTicked
    {
        get => isTicked;
        set
        {
            if (SetProperty(ref isTicked, value)) ticked();
        }
    }
}
