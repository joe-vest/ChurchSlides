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

    /// <summary>One per found Show, of every Kind, in Service order (CCLI-011); <see cref="UsageLogEntry.Reportable"/> marks the ones for the CSV.</summary>
    [JsonRequired] public ImmutableArray<UsageLogEntry> Entries { get; init; } = [];
}

/// <summary>One Show as it was when logged (CCLI-014).</summary>
public sealed record UsageLogEntry
{
    /// <summary>The Catalog Show: for a Show Copy, the Show it was forked from when it has one (C10.4 decision 3).</summary>
    [JsonRequired] public Id<Show> ShowId { get; init; }

    [JsonRequired] public string Title { get; init; } = "";
    public string? Authors { get; init; }
    public string? Copyright { get; init; }

    /// <summary>Trimmed; left out when the Show has none. A reportable entry always has one.</summary>
    public string? CcliSongNumber { get; init; }

    /// <summary>Counts in the CCLI report (CCLI-002, CCLI-020): not public domain and with a CCLI number.</summary>
    [JsonRequired] public bool Reportable { get; init; }
}
