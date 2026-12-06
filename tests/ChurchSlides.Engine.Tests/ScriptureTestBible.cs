using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Scripture.Index;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// A small Zefania Bible ("Testbook" = book 43, John) in a temp folder, opened through a cache, and a fake text measure:
/// the verse box (the tall one) holds <see cref="Capacity"/> characters, the reference box any number.
/// </summary>
internal sealed class ScriptureTestBible : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", Guid.NewGuid().ToString("N"));

    public ScriptureTestBible(params (int Chapter, int Verse, string Text)[] verses)
    {
        Directory.CreateDirectory(root);
        var xml = Path.Combine(root, "bible.xml");
        var chapters = verses.GroupBy(v => v.Chapter).Select(c =>
            $"<CHAPTER cnumber=\"{c.Key}\">" + string.Concat(c.Select(v => $"<VERS vnumber=\"{v.Verse}\">{v.Text}</VERS>")) + "</CHAPTER>");
        File.WriteAllText(xml, "<?xml version=\"1.0\"?><XMLBIBLE biblename=\"Test\"><BIBLEBOOK bnumber=\"43\" bname=\"Testbook\">"
            + string.Concat(chapters) + "</BIBLEBOOK></XMLBIBLE>");
        var opened = BibleCache.Open(Path.Combine(root, "cache"), Bible.Id.ToString(), xml);
        Assert.Null(opened.Error);
        Cache = opened.Bible!;
    }

    public Bible Bible { get; } = new() { Id = I<Bible>(7), Name = "Test Bible", Abbreviation = "TST" };

    public BibleCache Cache { get; }

    public int Capacity { get; set; } = 1000;

    /// <summary>How many times the measure was asked.</summary>
    public int Measured { get; private set; }

    public static Id<Template> ScriptureTemplateId => I<Template>(30);

    public static Template ScriptureTemplate(bool withReferenceBox = true) => new()
    {
        Id = ScriptureTemplateId,
        Name = "Scripture",
        Boxes =
        [
            new TemplateBox { Name = "Body", Geometry = new RectRelative(0.1, 0.1, 0.8, 0.6), Defaults = new TextDefaults { FontSizeRelative = 0.05 } },
            .. withReferenceBox ? [new TemplateBox { Name = "Reference", Geometry = new RectRelative(0.1, 0.75, 0.8, 0.1) }] : Array.Empty<TemplateBox>(),
            new TemplateBox { Name = "Copyright", Geometry = new RectRelative(0.1, 0.9, 0.8, 0.05), IsCopyrightBox = true },
        ],
    };

    public SlideFit Fit(bool withReferenceBox = true) => new(
        new TemplateSet([ScriptureTemplate(withReferenceBox)], [BuiltInCategories.Scripture with { DefaultTemplateId = ScriptureTemplateId }], null),
        new LibrarySettings(),
        Overflowing);

    public ScriptureSources Sources(bool withReferenceBox = true) =>
        new(id => id == Bible.Id.ToString() ? Bible : null, _ => new BibleCacheResult(Cache, null), Fit(withReferenceBox));

    public IEnumerable<Id<SlideTextBox>?> Overflowing(RenderModel model)
    {
        Measured++;
        return model.TextBoxes.Where(b => b.Geometry.Height > 0.3 && Text(b).Length > Capacity).Select(b => b.SourceId);
    }

    public static string Text(RenderTextBox box) => string.Concat(box.Paragraphs.SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
