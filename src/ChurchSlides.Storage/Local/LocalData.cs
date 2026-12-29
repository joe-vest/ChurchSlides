using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChurchSlides.Storage.Local;

/// <summary>
/// Machine-local data: never inside the Library and never synced (LIB-008, ARCH 9.1).
/// Folders are created when something writes to them.
/// </summary>
public sealed class LocalDataPaths
{
    public LocalDataPaths(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        Root = Path.GetFullPath(root);
    }

    public static LocalDataPaths Default() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChurchSlides"));

    public string Root { get; }

    public string SettingsFile => Path.Combine(Root, "settings.json");
    public string ImageCacheFolder => Path.Combine(Root, "cache", "images");
    public string BibleCacheFolder => Path.Combine(Root, "cache", "bibles");
    public string WaveformCacheFolder => Path.Combine(Root, "cache", "waveforms");
    public string DraftsFolder => Path.Combine(Root, "drafts");
    public string LogFile => Path.Combine(Root, "logs", "app.log");
    public string LastSessionFile => Path.Combine(Root, "last-session.json");
}

/// <summary>Machine-local settings. The Library path is the only place an absolute path may be stored (LIB-001).</summary>
public sealed record LocalSettings
{
    public string? LibraryPath { get; init; }

    /// <summary>The Output display's device name, such as <c>\\.\DISPLAY1</c>. Null: the first display that isn't the primary (LIVE-001).</summary>
    public string? OutputDisplay { get; init; }

    /// <summary>The Bible last chosen on a Scripture Item here, for the next new one (SVC-002, C7.2 decision 14).</summary>
    public string? LastBibleId { get; init; }

    /// <summary>The phone remote runs on this computer (REM-002). Off by default.</summary>
    public bool RemoteEnabled { get; init; }

    /// <summary>The phone remote's port (REM-002).</summary>
    public int RemotePort { get; init; } = DefaultRemotePort;

    /// <summary>The phone remote's access token, 128 random bits in base64url, made the first time it is turned on (REM-003).</summary>
    public string? RemoteToken { get; init; }

    /// <summary>The App password other programs send (REM-012, C11.4 decision 3), as the owner chose it. Null: programs have no access.</summary>
    public string? RemoteAppPassword { get; init; }

    /// <summary>The first-time firewall note was shown (REM-010).</summary>
    public bool RemoteNoteShown { get; init; }

    /// <summary>The Show Editor's Slide pane is open (C11.3 decision 9). Open by default; every Show Editor opens the way the last one was left.</summary>
    public bool SlidePaneOpen { get; init; } = true;

    /// <summary>The two projectors this computer controls (PRJ-001, C11.5 decision 8). No port: not set up.</summary>
    public ProjectorSettings Projector1 { get; init; } = new("Front");

    public ProjectorSettings Projector2 { get; init; } = new("Rear");

    public const int DefaultRemotePort = 8088;
}

/// <summary>A projector's name and its serial port, such as COM7 (PRJ-001).</summary>
public sealed record ProjectorSettings(string Name, string? Port = null);

public interface ILocalSettingsStore
{
    /// <summary>A missing, damaged or unreadable file gives defaults. Never throws.</summary>
    LocalSettings Load();

    SaveResult Save(LocalSettings settings);
}

public sealed class LocalSettingsStore(LocalDataPaths paths, AtomicWriteOptions? writeOptions = null) : ILocalSettingsStore
{
    private readonly AtomicFileWriter _writer = new(writeOptions);

    public LocalSettings Load()
    {
        var bytes = LocalFiles.TryRead(paths.SettingsFile);
        if (bytes is null) return new();
        try
        {
            var file = JsonSerializer.Deserialize(bytes, LocalJsonContext.Default.LocalSettingsFile);
            if (file is null) return new();
            return new()
            {
                LibraryPath = file.LibraryPath,
                OutputDisplay = file.OutputDisplay,
                LastBibleId = file.LastBibleId,
                RemoteEnabled = file.RemoteEnabled ?? false,
                RemotePort = file.RemotePort ?? LocalSettings.DefaultRemotePort,
                RemoteToken = file.RemoteToken,
                RemoteAppPassword = file.RemoteAppPassword,
                RemoteNoteShown = file.RemoteNoteShown ?? false,
                SlidePaneOpen = file.SlidePaneOpen ?? true,
                Projector1 = Projector(file.Projector1, Defaults.Projector1),
                Projector2 = Projector(file.Projector2, Defaults.Projector2),
            };
        }
        catch (JsonException)
        {
            return new();
        }
    }

    public SaveResult Save(LocalSettings settings)
    {
        var file = new LocalSettingsFile
        {
            LibraryPath = settings.LibraryPath,
            OutputDisplay = settings.OutputDisplay,
            LastBibleId = settings.LastBibleId,
            RemoteEnabled = settings.RemoteEnabled ? true : null,
            RemotePort = settings.RemotePort == LocalSettings.DefaultRemotePort ? null : settings.RemotePort,
            RemoteToken = settings.RemoteToken,
            RemoteAppPassword = settings.RemoteAppPassword,
            RemoteNoteShown = settings.RemoteNoteShown ? true : null,
            SlidePaneOpen = settings.SlidePaneOpen ? null : false,
            Projector1 = Projector(settings.Projector1, Defaults.Projector1),
            Projector2 = Projector(settings.Projector2, Defaults.Projector2),
        };
        return LocalFiles.Write(_writer, paths.SettingsFile, JsonSerializer.SerializeToUtf8Bytes(file, LocalJsonContext.Default.LocalSettingsFile));
    }

    private static LocalSettings Defaults { get; } = new();

    private static ProjectorSettings Projector(ProjectorFile? file, ProjectorSettings unset) =>
        file is null ? unset : new(string.IsNullOrWhiteSpace(file.Name) ? unset.Name : file.Name, string.IsNullOrWhiteSpace(file.Port) ? null : file.Port);

    private static ProjectorFile? Projector(ProjectorSettings settings, ProjectorSettings unset) =>
        settings == unset ? null : new() { Name = settings.Name, Port = settings.Port };
}

internal sealed record LocalSettingsFile
{
    public int SchemaVersion { get; init; } = 1;
    public string? LibraryPath { get; init; }

    /// <summary>Optional, added in C2.2. An optional field keeps schema 1.</summary>
    public string? OutputDisplay { get; init; }

    /// <summary>Optional, added in C7.2b.</summary>
    public string? LastBibleId { get; init; }

    /// <summary>Optional, added in C8.1a (the phone remote); absent means off, port 8088, no token, note not shown.</summary>
    public bool? RemoteEnabled { get; init; }

    public int? RemotePort { get; init; }
    public string? RemoteToken { get; init; }
    public bool? RemoteNoteShown { get; init; }

    /// <summary>Optional, added in C11.3b; absent means open.</summary>
    public bool? SlidePaneOpen { get; init; }

    /// <summary>Optional, added in C11.4a; absent means no access for programs.</summary>
    public string? RemoteAppPassword { get; init; }

    /// <summary>Optional, added in C11.5a; absent means no projector there.</summary>
    public ProjectorFile? Projector1 { get; init; }

    public ProjectorFile? Projector2 { get; init; }
}

internal sealed record ProjectorFile
{
    public string? Name { get; init; }
    public string? Port { get; init; }
}

internal static class LocalFiles
{
    /// <summary>Null when the file is missing or can't be read.</summary>
    public static byte[]? TryRead(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static SaveResult Write(AtomicFileWriter writer, string path, byte[] bytes)
    {
        try
        {
            var written = writer.Write(path, bytes);
            return new(SaveOutcome.Saved, Stamp: FileStamp.FromBytes(bytes, written));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(SaveOutcome.IoFailed, Error: ex.Message);
        }
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LocalSettingsFile))]
[JsonSerializable(typeof(DraftFile))]
[JsonSerializable(typeof(LastSessionFile))]
internal sealed partial class LocalJsonContext : JsonSerializerContext;
