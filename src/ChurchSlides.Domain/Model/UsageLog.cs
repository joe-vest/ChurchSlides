using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace ChurchSlides.Domain.Model;

/// <summary>
/// One Service's CCLI usage log, <c>logs/ccli/{service id}.json</c> (CCLI-013). A snapshot: later Show edits or deletions
/// don't change it (CCLI-014). Written while the Service is presented in Live (CCLI-010); logging again replaces it.
/// </summary>
public sealed record ServiceUsageLog
{
    [JsonRequired] public Id<Service> ServiceId { get; init; }
    [JsonRequired] public string ServiceName { get; init; } = "";

    /// <summary>The Service's date, not the day it was presented (CCLI-012).</summary>
    [JsonRequired] public DateOnly ServiceDate { get; init; }

    [JsonRequired] public DateTimeOffset LoggedAt { get; init; }

    /// <summary>One per reportable Show, in Service order (CCLI-011).</summary>
    [JsonRequired] public ImmutableArray<UsageLogEntry> Entries { get; init; } = [];
}

/// <summary>One reportable Show as it was when logged (CCLI-014).</summary>
public sealed record UsageLogEntry
{
    [JsonRequired] public Id<Show> ShowId { get; init; }
    [JsonRequired] public string Title { get; init; } = "";
    public string? Authors { get; init; }
    public string? Copyright { get; init; }
    [JsonRequired] public string CcliSongNumber { get; init; } = "";
}
