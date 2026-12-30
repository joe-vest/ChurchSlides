using System.Windows.Media;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Check;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests;

/// <summary>The sample Library the app offers: complete, clean and what the guide's lessons say it is (LIB-010, C11.6).</summary>
public sealed class StarterLibraryTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-starter-" + Guid.NewGuid().ToString("N"));
    private readonly FolderLibrary library;
    private readonly LoadedLibrary loaded;

    public StarterLibraryTests()
    {
        library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(Sta.Run(() => SampleSetup.Write(library, Path.Combine(root, "cache"))));
        loaded = LoadedLibrary.Load(library);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private IEnumerable<Show> Songs => loaded.Shows.Where(s => s.Kind == ShowKind.Song);

    [Fact]
    public void LIB_010_every_file_loads_and_a_second_write_changes_nothing()
    {
        Assert.Empty(library.Monitor.Scan().Problems);
        Assert.Equal(["Christmas Service", "Sunday Service"], loaded.Services.Select(s => s.Name).Order());
        Assert.Equal("Sunday Service", loaded.Services.MaxBy(s => s.Date)!.Name); // the one Home opens
        Assert.Equal(15, Songs.Count());

        var before = Files();
        Assert.NotEmpty(StarterLibrary.Write(library));
        Assert.Equal(before, Files());

        Dictionary<string, string> Files() => Directory.EnumerateFiles(library.Layout.Root, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))));
    }

    [Theory]
    [InlineData(CanvasAspect.Ratio16x10)]
    [InlineData(CanvasAspect.Ratio16x9)]
    [InlineData(CanvasAspect.Ratio4x3)]
    public void CHK_001_SCR_018_Check_finds_nothing_in_either_Service_on_any_canvas_so_all_text_fits(CanvasAspect canvas) => Sta.Run(() =>
    {
        foreach (var service in loaded.Services)
        {
            var warnings = ServiceCheck.Run(CheckInput.For(service, loaded) with
            {
                MediaExists = path => File.Exists(path.ResolveUnder(library.Layout.Root)),
                OutputFullScreen = true,
                Overflowing = SlideMeasure.Overflowing(canvas),
            });
            Assert.Empty(warnings.Select(w => $"{service.Name}: {w.Message}"));
        }
    });

    [Theory]
    [InlineData(CanvasAspect.Ratio16x10)]
    [InlineData(CanvasAspect.Ratio16x9)]
    [InlineData(CanvasAspect.Ratio4x3)]
    public void SLD_005_the_words_of_every_Show_in_the_Catalog_fit(CanvasAspect canvas) => Sta.Run(() =>
    {
        var overflowing = SlideMeasure.Overflowing(canvas);
        var tooLong = loaded.Shows.SelectMany(show => show.Slides.Select(slide => (show, slide)))
            .Where(x => overflowing(Resolve(x.show, x.slide)).Any()).Select(x => $"{x.show.Title}, {x.slide.Label}");
        Assert.Empty(tooLong);
    });

    [Fact]
    public void TPL_027_every_slide_finds_its_Template_boxes_and_every_font_comes_with_Windows() => Sta.Run(() =>
    {
        foreach (var show in loaded.Shows)
            Assert.All(show.Slides, slide => Assert.DoesNotContain(Resolve(show, slide).Problems, p => p is TemplateBoxNotFound or NoUsableTemplateBox or TextBoxUnplaced));

        var fonts = loaded.Templates.SelectMany(t => t.Boxes).Select(b => b.Defaults.FontFamily).Distinct().Order();
        Assert.Equal(["Georgia", "Segoe UI"], fonts);
        Assert.All(fonts, f => Assert.Contains(Fonts.SystemFontFamilies, s => s.Source == f));
    });

    [Fact]
    public void AS_02_next_reaches_every_slide_of_both_Services_but_the_Skipped_one()
    {
        foreach (var service in loaded.Services)
        {
            var sequence = ServiceSequence.Build(service, loaded.FindShow);
            Assert.All(sequence.Items, i => Assert.NotEmpty(i.Slides));
            var passedOver = sequence.All.Count(r => !sequence.Find(r)!.IsDisplayable);
            Assert.Equal(service.Name == "Sunday Service" ? 1 : 0, passedOver);
        }
    }

    [Fact]
    public void CCLI_005_every_song_is_public_domain_and_names_its_authors() =>
        Assert.All(Songs, s =>
        {
            Assert.True(s.Metadata!.IsPublicDomain, s.Title);
            Assert.False(string.IsNullOrWhiteSpace(s.Metadata.Authors), s.Title);
            Assert.Null(s.Metadata.CcliSongNumber);
        });

    /// <summary>The names the guide's lessons tell a reader to look for (C11.6 decision 2).</summary>
    [Fact]
    public void HLP_001_what_the_lessons_name_is_there()
    {
        var titles = loaded.Shows.Select(s => s.Title).ToList();
        foreach (var title in new[] { "Service countdown", "Welcome", "Amazing Grace", "Doxology", "Sermon outline", "Catechism" })
            Assert.Contains(title, titles);

        var amazingGrace = loaded.Shows.Single(s => s.Title == "Amazing Grace");
        Assert.Equal("Verse 3", Assert.Single(amazingGrace.Slides, s => s.SkippedByDefault).Label);

        var template = loaded.FindServiceTemplate(StarterLibrary.SundayMorningId)!;
        Assert.Equal("Sunday Morning", template.Name);
        Assert.Equal(["Opening song", "Hymn", "Sermon", "Communion liturgy", "Response song"], template.Items.OfType<PlaceholderItem>().Select(p => p.Placeholder.Label));
        Assert.Equal(["preacher", "sermonTitle", "catechismQuestion", "catechismAnswer"], template.Variables.Select(v => v.Name));

        // Lesson 2: the search for the Communion Placeholder offers exactly two Shows.
        var slot = template.Items.OfType<PlaceholderItem>().Single(p => p.Placeholder.Label == "Communion liturgy").Placeholder;
        Assert.Equal(2, loaded.Shows.Count(s => s.CategoryId == slot.CategoryFilter));
    }

    private RenderModel Resolve(Show show, Slide slide) =>
        SlideResolver.Resolve(slide, new ResolutionContext { Templates = loaded.TemplateSet, Library = loaded.Settings, Show = show });
}
