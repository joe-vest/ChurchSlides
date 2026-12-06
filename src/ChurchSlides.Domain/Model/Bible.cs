using System.Text.Json.Serialization;

namespace ChurchSlides.Domain.Model;

/// <summary>
/// An imported Bible (SCR-001, SCR-004, C7.1 decision 1): its display name and abbreviation, saved as
/// <c>bibles/{id}.json</c> beside the original Zefania file <c>bibles/{id}.xml</c>, which is never rewritten. A
/// Scripture Item's <c>BibleId</c> holds this Id as text.
/// </summary>
public sealed record Bible
{
    /// <summary>The longest abbreviation saving allows (SCR-004).</summary>
    public const int MaxAbbreviationLength = 10;

    [JsonRequired] public Id<Bible> Id { get; init; }
    [JsonRequired] public string Name { get; init; } = "";
    [JsonRequired] public string Abbreviation { get; init; } = "";
}
