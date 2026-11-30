namespace ChurchSlides.App.Tests;

/// <summary>The app's log file (C2.2 decision 12, SAFE-006).</summary>
public sealed class FileLogTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-log-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void SAFE_006_writes_lines_creating_the_folder()
    {
        var path = Path.Combine(root, "logs", "app.log");
        var log = new FileLog(path);

        log.Write("hello");
        log.Error("boom", new InvalidOperationException("bad"));

        var text = File.ReadAllText(path);
        Assert.Contains("hello", text);
        Assert.Contains("boom", text);
        Assert.Contains("InvalidOperationException", text);
    }

    [Fact]
    public void SAFE_006_rolls_to_one_old_file_past_the_cap()
    {
        var path = Path.Combine(root, "app.log");
        var log = new FileLog(path, maxBytes: 200);

        for (var i = 0; i < 50; i++)
            log.Write($"line {i:D2} with some padding text");

        Assert.True(File.Exists(path + ".1"));
        Assert.True(new FileInfo(path).Length < 300);
        Assert.Contains("line 49", File.ReadAllText(path));
        Assert.Equal(2, Directory.GetFiles(root).Length);
    }

    [Fact]
    public void SAFE_006_never_throws_when_the_folder_cant_be_written()
    {
        Directory.CreateDirectory(root);
        var blocker = Path.Combine(root, "not-a-folder");
        File.WriteAllText(blocker, "a file where the log folder should be");
        var log = new FileLog(Path.Combine(blocker, "logs", "app.log"));

        log.Write("goes nowhere");
        log.Error("also nowhere", new InvalidOperationException());
    }
}
