using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ChurchSlides.Domain.Model;

/// <summary>A pre-service check the operator dismissed. Rule and target are plain text keys (CHK-002).</summary>
public sealed record CheckDismissal
{
    [JsonRequired] public string Rule { get; init; } = "";
    public string? Target { get; init; }
}

/// <summary>
/// What belongs to one Service but isn't the run order: its Mode and dismissed checks (LIB-013). Stored in service-state/{service id}.json. No file means defaults.
/// </summary>
public sealed record ServiceState
{
    [JsonRequired] public Id<Service> ServiceId { get; init; }
    [JsonRequired] public ServiceMode Mode { get; init; } = ServiceMode.Rehearse;
    [JsonRequired] public ImmutableArray<CheckDismissal> Dismissals { get; init; } = [];

    public static ServiceState Defaults(Id<Service> serviceId) => new() { ServiceId = serviceId };
}
