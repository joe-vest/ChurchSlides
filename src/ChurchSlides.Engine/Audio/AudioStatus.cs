using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Engine.Audio;

/// <summary>
/// What the operator's audio indicator shows (AUD-013): the playing item and Show, position and length in file time,
/// and a notice (a missing file, a device change). Kept apart from <see cref="PresentationState"/> so position reports
/// don't make new states.
/// </summary>
public sealed record AudioStatus(
    Id<ServiceItem>? ItemId,
    string? ShowTitle,
    TimeSpan Position,
    TimeSpan? Length,
    string? Notice)
{
    public static readonly AudioStatus None = new(null, null, TimeSpan.Zero, null, null);

    public bool IsPlaying => ItemId is not null;
}
