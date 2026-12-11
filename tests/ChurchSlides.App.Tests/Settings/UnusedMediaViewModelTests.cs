using ChurchSlides.App.Settings;
using ChurchSlides.Domain;
using ChurchSlides.Engine;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>Settings ▸ Library ▸ Clean up unused media (C10.6 decisions 5-10; LIB-012), with a fake scan and Recycle Bin.</summary>
public sealed class UnusedMediaViewModelTests
{
    private const string Root = @"C:\Library";

    /// <summary>The files under media/, path and size; the fake Recycle Bin takes them away.</summary>
    private readonly List<(string Path, long Bytes)> media =
    [
        ("media/images/cross.jpg", 300 * 1024),
        ("media/audio/old.mp3", 2_621_440),
        ("media/images/sky.png", 1024),
    ];

    /// <summary>Files something uses: not unused.</summary>
    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<string> unreadable = [];
    private readonly FakeRecycleBin bin = new();
    private readonly List<string> log = [];
    private int scans;

    private UnusedMediaViewModel? vm;

    private UnusedMediaViewModel Vm => vm ??= Create();

    private UnusedMediaViewModel Create()
    {
        bin.Taken = full => media.RemoveAll(m => P(m.Path).ResolveUnder(Root) == full);
        var created = new UnusedMediaViewModel(Scan, Root, bin, log.Add, work => { work(); return Task.CompletedTask; });
        Assert.True(created.ScanAsync().IsCompleted);
        return created;
    }

    private static LibraryRelativePath P(string path) => LibraryRelativePath.Create(path);

    private MediaScan Scan()
    {
        scans++;
        if (unreadable.Count > 0) return new([], [.. unreadable], media.Count);
        return new([.. media.Where(m => !used.Contains(m.Path)).OrderBy(m => m.Path, StringComparer.Ordinal).Select(m => new MediaFileInfo(P(m.Path), m.Bytes))], [], media.Count);
    }

    private string[] Names() => [.. Vm.Rows.Select(r => r.Name)];

    private void Tick(params string[] names)
    {
        foreach (var row in Vm.Rows.Where(r => names.Contains(r.Name))) row.IsTicked = true;
    }

    [Fact]
    public void LIB_012_nothing_is_ticked_at_first_and_tick_all_ticks_every_file()
    {
        Assert.Equal(["audio/old.mp3", "images/cross.jpg", "images/sky.png"], Names());
        Assert.Equal(["2.5 MB", "300 KB", "1 KB"], Vm.Rows.Select(r => r.Size));
        Assert.Equal(["MP3", "JPG", "PNG"], Vm.Rows.Select(r => r.Type));
        Assert.All(Vm.Rows, r => Assert.False(r.IsTicked));
        Assert.False(Vm.MoveCommand.CanExecute(null));

        Vm.TickAllCommand.Execute(null);

        Assert.All(Vm.Rows, r => Assert.True(r.IsTicked));
        Assert.True(Vm.MoveCommand.CanExecute(null));

        Vm.TickNoneCommand.Execute(null);

        Assert.All(Vm.Rows, r => Assert.False(r.IsTicked));
        Assert.False(Vm.MoveCommand.CanExecute(null));
    }

    [Fact]
    public void LIB_012_the_ticked_total_counts_files_and_megabytes()
    {
        Assert.Equal("0 files selected", Vm.TickedText);

        Tick("images/cross.jpg");
        Assert.Equal("1 file, 300 KB selected", Vm.TickedText);

        Tick("audio/old.mp3");
        Assert.Equal("2 files, 2.8 MB selected", Vm.TickedText);
    }

    [Fact]
    public async Task LIB_012_only_ticked_files_go_to_the_recycle_bin()
    {
        Tick("images/cross.jpg", "audio/old.mp3");

        await Vm.MoveCommand.ExecuteAsync(null);

        Assert.Equal([P("media/audio/old.mp3").ResolveUnder(Root), P("media/images/cross.jpg").ResolveUnder(Root)], bin.Moved);
        Assert.Equal("Moved 2 files (2.8 MB) to the Recycle Bin.", Vm.Note);
        Assert.Contains(log, l => l.StartsWith("Unused media: moved media/images/cross.jpg", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LIB_012_a_failed_move_is_reported_and_the_rest_carry_on()
    {
        bin.Failures[P("media/audio/old.mp3").ResolveUnder(Root)] = "The file is open in another program.";
        Vm.TickAllCommand.Execute(null);

        await Vm.MoveCommand.ExecuteAsync(null);

        Assert.Equal(2, bin.Moved.Count);
        Assert.Equal("Moved 2 files (301 KB) to the Recycle Bin.\nCouldn't move audio/old.mp3: The file is open in another program.", Vm.Note);
        Assert.Equal(["audio/old.mp3"], Names());
        Assert.Contains(log, l => l.Contains("couldn't move media/audio/old.mp3", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LIB_012_a_file_used_since_the_scan_is_kept()
    {
        Vm.TickAllCommand.Execute(null);
        used.Add("media/images/cross.jpg"); // a sync brought a Show that uses it

        await Vm.MoveCommand.ExecuteAsync(null);

        Assert.DoesNotContain(P("media/images/cross.jpg").ResolveUnder(Root), bin.Moved);
        Assert.Equal("Moved 2 files (2.5 MB) to the Recycle Bin.\nKept images/cross.jpg: it's used now.", Vm.Note);
    }

    [Fact]
    public async Task LIB_012_the_list_is_scanned_again_after_moving()
    {
        Tick("images/sky.png");
        var before = scans;

        await Vm.MoveCommand.ExecuteAsync(null);

        Assert.Equal(before + 2, scans); // once before moving, once after
        Assert.Equal(["audio/old.mp3", "images/cross.jpg"], Names());
        Assert.All(Vm.Rows, r => Assert.False(r.IsTicked));
        Assert.Contains(log, l => l.StartsWith("Unused media: 2 files in media, 2 unused, in ", StringComparison.Ordinal));
    }

    [Fact]
    public void LIB_012_every_file_used_says_so()
    {
        used.UnionWith(media.Select(m => m.Path));

        Assert.Empty(Vm.Rows);
        Assert.Equal("Every file in media is used.", Vm.EmptyText);
        Assert.Contains("Unused media: 3 files in media, 0 unused, in ", log[0], StringComparison.Ordinal);
    }

    [Fact]
    public void LIB_012_unreadable_files_show_the_message_and_no_list()
    {
        unreadable.AddRange(["shows/a.json", "draft show/b.json"]);

        Assert.Empty(Vm.Rows);
        Assert.Null(Vm.EmptyText);
        Assert.Equal(
            "2 files can't be read, so ChurchSlides can't tell which media they use: shows/a.json, draft show/b.json. See Library problems on Home.",
            Vm.UnreadableText);
        Assert.False(Vm.MoveCommand.CanExecute(null));
    }

    [Fact]
    public void LIB_012_no_recycle_bin_on_the_drive_greys_the_move()
    {
        bin.Available = false;

        Vm.TickAllCommand.Execute(null);

        Assert.Equal(3, Vm.Rows.Count);
        Assert.False(Vm.MoveCommand.CanExecute(null));
        Assert.Equal("This Library's drive has no Recycle Bin, so ChurchSlides won't delete from it.", Vm.NoRecycleBinText);
    }

    [Fact]
    public void LIB_012_a_scan_the_disk_refuses_says_why_and_lists_nothing()
    {
        var failing = new UnusedMediaViewModel(
            () => throw new IOException("The network name is no longer available."), Root, bin, log.Add, work => { work(); return Task.CompletedTask; });

        Assert.True(failing.ScanAsync().IsCompleted);

        Assert.Empty(failing.Rows);
        Assert.Null(failing.EmptyText);
        Assert.Equal("ChurchSlides can't look through the Library: The network name is no longer available.", failing.UnreadableText);
        Assert.False(failing.IsBusy);
    }

    private sealed class FakeRecycleBin : IRecycleBin
    {
        public bool Available { get; set; } = true;
        public Dictionary<string, string> Failures { get; } = [];
        public List<string> Moved { get; } = [];
        public Action<string> Taken { get; set; } = _ => { };

        public bool IsAvailableFor(string folder) => Available;

        public string? Move(string fullPath)
        {
            if (Failures.TryGetValue(fullPath, out var reason)) return reason;
            Moved.Add(fullPath);
            Taken(fullPath);
            return null;
        }
    }
}
