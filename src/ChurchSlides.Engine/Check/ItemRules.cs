using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;

namespace ChurchSlides.Engine.Check;

/// <summary>Unfilled Placeholders (CHK-001, SVC-034).</summary>
internal sealed class PlaceholderRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Sequence.Items
            .Select((item, n) => (item, n))
            .Where(x => x.item.Status == SequenceItemStatus.UnfilledPlaceholder)
            .Select(x => new CheckWarning(CheckRules.Placeholder, x.item.ItemId.ToString(),
                $"{context.ItemName(x.n)}: Placeholder not filled.", x.item.ItemId));
}

/// <summary>Show References whose Show isn't in the Catalog, named by the title they kept (CHK-001, SVC-026).</summary>
internal sealed class MissingShowRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Sequence.Items
            .Select((item, n) => (item, n))
            .Where(x => x.item.Status == SequenceItemStatus.MissingShow)
            .Select(x => new CheckWarning(CheckRules.MissingShow, x.item.ItemId.ToString(),
                Message(x.n, (context.Service.Items[x.n] as ShowReferenceItem)?.ShowTitle), x.item.ItemId));

    /// <summary>"3. Missing show: Amazing Grace.", or "3. Missing show." with no title kept.</summary>
    private static string Message(int index, string? title) =>
        string.IsNullOrWhiteSpace(title) ? $"{index + 1}. Missing show." : $"{index + 1}. Missing show: {title}.";
}

/// <summary>
/// Scripture Items with a reference (CHK-001, C7.2 decision 11): a Bible no longer in the Library, slides that couldn't
/// be made, and slides kept from an earlier reference because the one typed since can't be read (C11.2 decision 5).
/// Empty references are the Placeholder rule's.
/// </summary>
internal sealed class ScriptureRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        for (var n = 0; n < context.Service.Items.Length; n++)
        {
            if (context.Service.Items[n] is not ScriptureItem item || string.IsNullOrWhiteSpace(item.Scripture.Reference)) continue;

            var bibleExists = context.Input.BibleExists(item.Scripture.BibleId);
            if (!bibleExists)
                yield return new CheckWarning(CheckRules.ScriptureBible, item.Id.ToString(),
                    $"{context.ItemName(n)}: the Bible isn't in this Library, so the slides can't be regenerated.", item.Id);
            if (item.Generated is null)
                yield return new CheckWarning(CheckRules.ScriptureSlides, item.Id.ToString(),
                    $"{context.ItemName(n)}: no slides (the reference couldn't be read).", item.Id);
            else if (bibleExists && context.Input.ReferenceError(item.Scripture) is not null)
                yield return new CheckWarning(CheckRules.ScriptureReference, item.Id.ToString(),
                    $"{context.ItemName(n)}: the reference couldn't be read, so the slides are from an earlier one.", item.Id);
        }
    }
}

/// <summary>Songs, not public domain, without a copyright notice or authors (CHK-001, CCLI-003).</summary>
internal sealed class SongDetailsRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        SongRules.Songs(context)
            .Where(x => string.IsNullOrWhiteSpace(x.Show.Metadata?.Copyright) || string.IsNullOrWhiteSpace(x.Show.Metadata?.Authors))
            .Select(x => new CheckWarning(CheckRules.SongDetails, x.ItemId.ToString(),
                $"{context.ItemName(x.Index)}: {Missing(x.Show.Metadata)} missing.", x.ItemId));

    private static string Missing(SongMetadata? metadata) =>
        (string.IsNullOrWhiteSpace(metadata?.Copyright), string.IsNullOrWhiteSpace(metadata?.Authors)) switch
        {
            (true, true) => "copyright and authors",
            (true, false) => "copyright",
            _ => "authors",
        };
}

/// <summary>Songs with no CCLI number that aren't marked public domain (CHK-001, CCLI-002).</summary>
internal sealed class SongCcliRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        SongRules.Songs(context)
            .Where(x => string.IsNullOrWhiteSpace(x.Show.Metadata?.CcliSongNumber))
            .Select(x => new CheckWarning(CheckRules.SongCcli, x.ItemId.ToString(),
                $"{context.ItemName(x.Index)}: no CCLI number, and not marked public domain.", x.ItemId));
}

/// <summary>Audio Cues on slides the Show no longer has (CHK-001, AUD-005). One warning per Show in the Service.</summary>
internal sealed class CueSlideRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Sequence.Items
            .Select((item, n) => (item, n))
            .Where(x => x.item.Show is { Audio: { } audio } show && audio.Cues.Any(c => !show.Slides.Any(s => s.Id == c.SlideId)))
            .Select(x => new CheckWarning(CheckRules.CueSlide, x.item.ItemId.ToString(),
                $"{context.ItemName(x.n)}: an audio Cue points at a slide that was deleted.", x.item.ItemId));
}

internal static class SongRules
{
    /// <summary>Songs played from the Service (references found, Show Copies) that aren't public domain.</summary>
    public static IEnumerable<(Show Show, Id<ServiceItem> ItemId, int Index)> Songs(CheckContext context) =>
        context.Service.Items
            .Select((item, n) => (show: item is ShowItem ? context.Sequence.Items[n].Show : null, item.Id, n))
            .Where(x => x.show is { Kind: ShowKind.Song } song && song.Metadata?.IsPublicDomain != true)
            .Select(x => (x.show!, x.Id, x.n));
}
