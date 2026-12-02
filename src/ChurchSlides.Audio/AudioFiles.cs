using NAudio.Wave;

namespace ChurchSlides.Audio;

/// <summary>Facts about audio files for the cue editor (C4.2 decision 11).</summary>
public static class AudioFiles
{
    /// <summary>An MP3's length from its frame headers (no decoding), or null when the file is missing or unreadable.</summary>
    public static TimeSpan? LengthOf(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var reader = new Mp3FileReader(path);
            return reader.TotalTime;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException or ArgumentException or FormatException)
        {
            return null; // SAFE-006: the tab shows the file as missing
        }
    }
}
