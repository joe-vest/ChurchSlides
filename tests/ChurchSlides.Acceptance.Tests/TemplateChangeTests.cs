using System.Security.Cryptography;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.Acceptance.Tests;

/// <summary>
/// AS-05 on the sample Library, through the Template editor's session: changing the Hymns Category's default Template
/// changes every hymn at its next display, without touching a Show file (TPL-003, TPL-013, TPL-023, TPL-024).
/// </summary>
public sealed class TemplateChangeTests : IDisposable
{
    private const string Red = "#FF0000";
    private static readonly RectRelative Detached = new(0.6, 0.6, 0.3, 0.2);
    private static readonly RectRelative Moved = new(0.1, 0.3, 0.8, 0.5);
    private static readonly Background Navy = new() { Kind = MediaKind.SolidColor, ColorHex = "#0B2545" };

    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesAcceptance", Guid.NewGuid().ToString("N"));

    private string LibraryFolder => Path.Combine(root, "Library");

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private Dictionary<string, string> ShowFileHashes() =>
        Directory.GetFiles(Path.Combine(LibraryFolder, "shows")).ToDictionary(f => f, f => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))));

    [Fact]
    public void AS_05_TPL_003_TPL_013_changing_the_hymns_default_template_changes_every_hymn_and_no_show_file()
    {
        var library = new FolderLibrary(LibraryFolder);
        Assert.Empty(SampleLibrary.Write(library));

        // Amazing Grace: inline red on the first slide, a detached text box on the second.
        var grace = library.Shows.Load(SampleLibrary.AmazingGraceId)!;
        var show = grace.Result.Value!;
        var first = show.Slides[0].TextBoxes[0];
        var red = first with { Content = new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Amazing grace!", Format = new RunFormat { ColorHex = Red } }] }] } };
        var second = show.Slides[1].TextBoxes[0] with { Geometry = Detached };
        show = show with
        {
            Slides = show.Slides
                .SetItem(0, show.Slides[0] with { TextBoxes = [red] })
                .SetItem(1, show.Slides[1] with { TextBoxes = [second] }),
        };
        Assert.True(library.Shows.Save(show, grace.Stamp).Succeeded);

        var loaded = LoadedLibrary.Load(library);
        var hymns = loaded.Categories.Single(c => c.Name == "Hymns");
        var templateId = hymns.DefaultTemplateId!.Value;
        var before = ShowFileHashes();

        // The Template editor: new background and body position, then Save.
        var drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
        var session = TemplateEditSession.Open(library, loaded, drafts, templateId, new FixedClock(), loaded.Put, out var problem)
            ?? throw new InvalidOperationException(problem);
        var template = TemplateEditing.SetBackground(session.Draft, Navy).Template;
        template = TemplateEditing.MoveBox(template, "Body", Moved).Template;
        session.Change(template);
        Assert.IsType<EditSaveResult.Saved>(session.Save());

        var hymnShows = loaded.Shows.Where(s => s.CategoryId == hymns.Id).ToList();
        Assert.True(hymnShows.Count >= 2);
        foreach (var hymn in hymnShows)
        {
            foreach (var slide in hymn.Slides)
            {
                var model = SlideResolver.Resolve(slide, new ResolutionContext { Templates = loaded.TemplateSet, Library = loaded.Settings, Show = hymn });
                Assert.Equal(Navy, model.Background);
                var body = model.TextBoxes.Single(b => !b.IsCopyright);
                var expected = slide.TextBoxes[0].Geometry ?? Moved;
                Assert.Equal(expected, body.Geometry);
            }
        }

        var graceNow = loaded.FindShow(SampleLibrary.AmazingGraceId)!;
        RenderModel Model(int n) => SlideResolver.Resolve(graceNow.Slides[n], new ResolutionContext { Templates = loaded.TemplateSet, Library = loaded.Settings, Show = graceNow });
        Assert.Equal(Detached, Model(1).TextBoxes.Single(b => !b.IsCopyright).Geometry); // TPL-023
        Assert.Equal(Red, Model(0).TextBoxes.Single(b => !b.IsCopyright).Paragraphs[0].Runs[0].Style.ColorHex); // TPL-024

        Assert.Equal(before, ShowFileHashes()); // TPL-003: no Show file was rewritten
    }
}
