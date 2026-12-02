namespace ChurchSlides.Audio.Tests;

/// <summary>The cue editor reads a file's length; a lost or broken file gives none (C4.2 decision 11).</summary>
public sealed class AudioFilesTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "churchslides-audiofiles-" + Guid.NewGuid().ToString("N"));

    public AudioFilesTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void SAFE_006_a_missing_file_has_no_length() =>
        Assert.Null(AudioFiles.LengthOf(Path.Combine(folder, "gone.mp3")));

    [Fact]
    public void SAFE_006_a_file_that_is_not_an_mp3_has_no_length()
    {
        var path = Path.Combine(folder, "notes.mp3");
        File.WriteAllText(path, "not audio at all");

        Assert.Null(AudioFiles.LengthOf(path));
    }
}
