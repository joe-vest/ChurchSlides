using System.Text.Json;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Storage.Local;

/// <summary>
/// What the app was doing when it last ran (SAFE-005, C9.1 decision 1). <see cref="Running"/> is set at startup and
/// cleared by a clean exit, so a file still saying it at the next start means a crash. While presenting, the slide on
/// the Output is kept here so the app can reopen at it.
/// </summary>
public sealed record LastSession
{
    public bool Running { get; init; }
    public Id<Service>? ServiceId { get; init; }
    public Id<ServiceItem>? ItemId { get; init; }
    public Id<Slide>? SlideId { get; init; }
    public bool Presenting { get; init; }
}

public interface ILastSessionStore
{
    /// <summary>A missing, damaged or unreadable file reads as a clean exit (<c>new LastSession()</c>). Never throws.</summary>
    LastSession Load();

    SaveResult Save(LastSession session);
}

/// <summary><c>last-session.json</c> in machine-local storage, written atomically.</summary>
public sealed class LastSessionStore(LocalDataPaths paths, AtomicWriteOptions? writeOptions = null) : ILastSessionStore
{
    private readonly AtomicFileWriter _writer = new(writeOptions);

    public LastSession Load()
    {
        var bytes = LocalFiles.TryRead(paths.LastSessionFile);
        if (bytes is null) return new();
        try
        {
            var file = JsonSerializer.Deserialize(bytes, LocalJsonContext.Default.LastSessionFile);
            if (file is null) return new();
            return new()
            {
                Running = file.Running,
                ServiceId = file.ServiceId is { } service ? new(service) : null,
                ItemId = file.ItemId is { } item ? new(item) : null,
                SlideId = file.SlideId is { } slide ? new(slide) : null,
                Presenting = file.Presenting,
            };
        }
        catch (JsonException)
        {
            return new();
        }
    }

    public SaveResult Save(LastSession session)
    {
        var file = new LastSessionFile
        {
            Running = session.Running,
            ServiceId = session.ServiceId?.Value,
            ItemId = session.ItemId?.Value,
            SlideId = session.SlideId?.Value,
            Presenting = session.Presenting,
        };
        return LocalFiles.Write(_writer, paths.LastSessionFile, JsonSerializer.SerializeToUtf8Bytes(file, LocalJsonContext.Default.LastSessionFile));
    }
}

internal sealed record LastSessionFile
{
    public int SchemaVersion { get; init; } = 1;
    public bool Running { get; init; }
    public Guid? ServiceId { get; init; }
    public Guid? ItemId { get; init; }
    public Guid? SlideId { get; init; }
    public bool Presenting { get; init; }
}
