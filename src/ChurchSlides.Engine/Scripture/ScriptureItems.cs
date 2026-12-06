using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Scripture.References;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine.Scripture;

/// <summary>Where a Scripture Item's Bible is read from while editing (SCR-008: never while presenting).</summary>
public sealed record ScriptureSources(Func<string, Bible?> FindBible, Func<Bible, BibleCacheResult> OpenBible, SlideFit Fit)
{
    /// <summary>The loaded Library's Bibles, opened through the local cache folder.</summary>
    public static ScriptureSources For(LoadedLibrary library, LibraryLayout layout, string cacheFolder, Func<RenderModel, IEnumerable<Id<SlideTextBox>?>> overflowing) => new(
        id => Guid.TryParse(id, out var guid) ? library.FindBible(new Id<Bible>(guid)) : null,
        bible => BibleCache.Open(cacheFolder, bible.Id.ToString(), BibleFiles.XmlPath(layout, bible.Id)),
        new SlideFit(library.TemplateSet, library.Settings, overflowing));
}

/// <summary>
/// The item after a change, and the error that kept its slides as they were, if any. <see cref="NoReferenceBox"/> says
/// the slides were made without the reference line the item asks for (C7.2 decision 5).
/// </summary>
public sealed record ScriptureEdit(ScriptureItem Item, string? Error = null, bool NoReferenceBox = false);

/// <summary>
/// Scripture Item changes (SCR-006..012, SCR-021; C7.2 decision 9). The label never regenerates; every other change
/// does, which replaces hand edits and clears <see cref="ScriptureItem.SlidesEdited"/> (the view asks first). An empty
/// reference leaves no slides. An error keeps the new value (the reference as typed) and the old slides.
/// </summary>
public static class ScriptureItems
{
    public const string BibleMissing = "The Bible isn't in this Library.";
    public const string NoBible = "Choose a Bible.";

    /// <summary>An empty slot (SVC-002, C7.2 decision 14): the Category's Template, verse numbers and reference line on.</summary>
    public static ScriptureItem New(string label, string bibleId, Id<Template>? templateId = null) => new()
    {
        Id = Id<ServiceItem>.New(),
        Scripture = new ScriptureSpec { Label = label.Trim(), BibleId = bibleId, Reference = "", TemplateId = templateId },
    };

    public static ScriptureItem SetLabel(ScriptureItem item, string label) =>
        item with { Scripture = item.Scripture with { Label = label.Trim() } };

    public static ScriptureEdit SetBible(ScriptureItem item, string bibleId, ScriptureSources sources) =>
        Regenerate(item with { Scripture = item.Scripture with { BibleId = bibleId } }, sources);

    public static ScriptureEdit SetReference(ScriptureItem item, string reference, ScriptureSources sources) =>
        Regenerate(item with { Scripture = item.Scripture with { Reference = reference.Trim() } }, sources);

    public static ScriptureEdit SetTemplate(ScriptureItem item, Id<Template>? templateId, ScriptureSources sources) =>
        Regenerate(item with { Scripture = item.Scripture with { TemplateId = templateId } }, sources);

    public static ScriptureEdit SetVerseNumbers(ScriptureItem item, bool on, ScriptureSources sources) =>
        Regenerate(item with { Scripture = item.Scripture with { ShowVerseNumbers = on } }, sources);

    public static ScriptureEdit SetReferenceLine(ScriptureItem item, bool on, ScriptureSources sources) =>
        Regenerate(item with { Scripture = item.Scripture with { ShowReferenceLine = on } }, sources);

    /// <summary>Makes the slides again from the item's settings (SCR-011, SCR-012).</summary>
    public static ScriptureEdit Regenerate(ScriptureItem item, ScriptureSources sources)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(sources);

        var spec = item.Scripture;
        if (string.IsNullOrWhiteSpace(spec.Reference))
            return new(item with { Generated = null, SlidesEdited = false });
        if (spec.BibleId.Length == 0)
            return new(item, NoBible);
        if (sources.FindBible(spec.BibleId) is not { } bible)
            return new(item, BibleMissing);
        var opened = sources.OpenBible(bible);
        if (opened.Bible is not { } cache)
            return new(item, opened.Error);

        var parsed = ReferenceParser.Parse(spec.Reference, cache.Index);
        if (parsed.Passage is not { } passage)
            return new(item, parsed.Error);

        var made = ScriptureGenerator.Generate(spec, bible, cache, passage, sources.Fit);
        return new(item with { Generated = made.Show, SlidesEdited = false }, null, made.NoReferenceBox);
    }

    /// <summary>
    /// The Bible for a new Scripture Item at <paramref name="index"/> (SVC-002, C7.2 decision 14): that of the nearest
    /// Scripture Item above it, else <paramref name="lastBibleId"/>, else the first by name; Bibles no longer in the
    /// Library are passed over. Null when the Library has none.
    /// </summary>
    public static string? DefaultBible(Service service, int index, string? lastBibleId, IReadOnlyList<Bible> bibles)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(bibles);

        bool Present(string? id) => id is not null && bibles.Any(b => b.Id.ToString() == id);
        var above = service.Items.Take(Math.Clamp(index, 0, service.Items.Length)).Reverse()
            .OfType<ScriptureItem>().Select(s => s.Scripture.BibleId).FirstOrDefault(Present);
        return above
            ?? (Present(lastBibleId) ? lastBibleId : null)
            ?? bibles.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault()?.Id.ToString();
    }
}
