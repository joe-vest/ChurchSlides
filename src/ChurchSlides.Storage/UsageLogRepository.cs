using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;

namespace ChurchSlides.Storage;

/// <summary>What <see cref="IUsageLogRepository.LoadAll"/> found: the readable logs, and a line for each file skipped.</summary>
public sealed record UsageLogLoad(IReadOnlyList<ServiceUsageLog> Logs, IReadOnlyList<string> Skipped);

/// <summary>
/// One CCLI usage log per Service, <c>logs/ccli/{service id}.json</c> (CCLI-013). Saving replaces the file, never
/// appends; the last write wins. Deleting a Service doesn't touch its log (CCLI-015).
/// </summary>
public interface IUsageLogRepository
{
    /// <summary>Null when the Service has no log, or its file can't be read.</summary>
    ServiceUsageLog? Load(Id<Service> serviceId);

    /// <summary>Every log; a broken or newer file is skipped and named in <see cref="UsageLogLoad.Skipped"/>.</summary>
    UsageLogLoad LoadAll();

    SaveResult Save(ServiceUsageLog log);
}

internal sealed class UsageLogRepository(string folder, LibraryFileStore files) : IUsageLogRepository
{
    private string PathFor(Id<Service> id) => Path.Combine(folder, id + ".json");

    public ServiceUsageLog? Load(Id<Service> serviceId) => files.Load<ServiceUsageLog>(PathFor(serviceId))?.Result.Value;

    public UsageLogLoad LoadAll()
    {
        if (!Directory.Exists(folder)) return new([], []);

        var logs = new List<ServiceUsageLog>();
        var skipped = new List<string>();
        var paths = Directory.EnumerateFiles(folder, "*.json").Order(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var result = files.Load<ServiceUsageLog>(path)?.Result;
            if (result is { Status: LoadStatus.Ok or LoadStatus.ReadOnlyNewer, Value: { } log }) logs.Add(log);
            else skipped.Add(result?.Error ?? $"{Path.GetFileName(path)}: can't be read.");
        }

        return new(logs, skipped);
    }

    public SaveResult Save(ServiceUsageLog log)
    {
        var problems = SaveValidation.Validate(log);
        if (problems.Count > 0) return new(SaveOutcome.Invalid, Problems: problems);
        return files.Save(PathFor(log.ServiceId), log, expected: null, overwrite: true);
    }
}
