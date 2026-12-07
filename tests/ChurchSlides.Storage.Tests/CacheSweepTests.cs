using ChurchSlides.Storage.Local;

namespace ChurchSlides.Storage.Tests;

/// <summary>PLT-005: the startup sweep of the disk caches (C9.2 decision 3).</summary>
public class CacheSweepTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    /// <summary>Files named a, b, c... of <paramref name="size"/> bytes each, a the oldest-written.</summary>
    private static void WriteFiles(TempFolder temp, int count, int size)
    {
        Directory.CreateDirectory(temp.Path);
        for (var i = 0; i < count; i++)
        {
            var path = temp.Combine($"{(char)('a' + i)}.jpg");
            File.WriteAllBytes(path, new byte[size]);
            File.SetLastWriteTimeUtc(path, Start.AddMinutes(i));
        }
    }

    [Fact]
    public void PLT_005_sweep_leaves_a_folder_under_its_cap_alone()
    {
        using var temp = new TempFolder();
        WriteFiles(temp, 4, 100);
        var lines = new List<string>();

        Assert.Equal(0, CacheSweep.Run(temp.Path, 400, lines.Add));

        Assert.Equal(["a.jpg", "b.jpg", "c.jpg", "d.jpg"], temp.Files());
        Assert.Empty(lines);
    }

    [Fact]
    public void PLT_005_sweep_of_a_missing_folder_does_nothing()
    {
        using var temp = new TempFolder();
        Assert.Equal(0, CacheSweep.Run(temp.Path, 400, _ => { }));
    }

    [Fact]
    public void PLT_005_sweep_deletes_oldest_until_under_half_the_cap()
    {
        using var temp = new TempFolder();
        WriteFiles(temp, 6, 100); // 600 bytes against a cap of 500: down to 250 or less
        var lines = new List<string>();

        Assert.Equal(4, CacheSweep.Run(temp.Path, 500, lines.Add));

        Assert.Equal(["e.jpg", "f.jpg"], temp.Files());
        Assert.StartsWith($"Cache sweep: deleted 4 files from {temp.Path}", Assert.Single(lines));
    }

    [Fact]
    public void PLT_005_sweep_skips_a_locked_file()
    {
        using var temp = new TempFolder();
        WriteFiles(temp, 6, 100);
        var lines = new List<string>();

        using (new FileStream(temp.Combine("a.jpg"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Equal(4, CacheSweep.Run(temp.Path, 500, lines.Add));

        Assert.Equal(["a.jpg", "f.jpg"], temp.Files()); // a is kept, so e goes too
        Assert.Equal(2, lines.Count);
        Assert.StartsWith("Cache sweep: skipped ", lines[0]);
        Assert.Contains("a.jpg", lines[0]);
    }
}
