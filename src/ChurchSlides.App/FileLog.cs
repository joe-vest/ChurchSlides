using System.Globalization;

namespace ChurchSlides.App;

/// <summary>
/// The app's log (C2.2 decision 12): one file, renamed to <c>.1</c> past the cap, so at most two. Thread-safe. Never
/// throws: a log that can't be written must not take the app down (SAFE-006). No telemetry (PLT-009).
/// </summary>
public sealed class FileLog(string path, long maxBytes = 1 << 20)
{
    private readonly Lock gate = new();

    public void Write(string message)
    {
        try
        {
            lock (gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var file = new FileInfo(path);
                if (file.Exists && file.Length > maxBytes)
                    File.Move(path, path + ".1", overwrite: true);
                var stamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                File.AppendAllText(path, $"{stamp} {message}{Environment.NewLine}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nowhere to report it.
        }
    }

    public void Error(string what, Exception error) => Write($"{what}: {error}");
}
