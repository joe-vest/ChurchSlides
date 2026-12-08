using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.Storage.Tests;

/// <summary>The sample Library the app offers when it finds none (C2.2 decision 4, LIB-010).</summary>
public class SampleLibraryTests
{
    [Fact]
    public void LIB_010_the_sample_library_loads_through_folder_library_with_no_problems()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);

        Assert.Empty(SampleLibrary.Write(library));

        var scan = library.Monitor.Scan();
        Assert.Empty(scan.Problems);
        Assert.All(library.Shows.LoadAll(), f => Assert.Equal(LoadStatus.Ok, f.Result.Status));
        Assert.Equal(11, library.Shows.LoadAll().Count);
        Assert.Equal(4, library.Templates.LoadAll().Count);
        var service = Assert.Single(library.Services.LoadAll()).Result.Value!;
        Assert.Equal(SampleLibrary.ServiceId, service.Id);
        Assert.Contains(library.Categories.Load().Result.Value!.Categories, c => c.Id == BuiltInCategories.ScriptureId);
    }

    [Fact]
    public void SVC_026_sample_Service_has_a_titled_missing_Show()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);
        var shows = library.Shows.LoadAll().Select(f => f.Result.Value!).ToDictionary(s => s.Id);
        var service = library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;
        var references = service.Items.OfType<ShowReferenceItem>().ToList();

        var missing = Assert.Single(references, r => !shows.ContainsKey(r.ShowId));
        Assert.Equal(SampleLibrary.MissingShowTitle, missing.ShowTitle);
        Assert.All(references.Where(r => r != missing), r => Assert.Equal(shows[r.ShowId].Title, r.ShowTitle));
    }

    [Fact]
    public void CAT_008_sample_Library_has_tags_and_a_chosen_title_color()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);
        var shows = library.Shows.LoadAll().Select(f => f.Result.Value!).ToDictionary(s => s.Title);
        var search = new CatalogSearch();
        search.Load(library);

        Assert.Equal(["Communion", "Morning"], search.Tags());
        Assert.Equal(["Communion"], shows["Doxology"].Tags.ToArray());
        Assert.Equal(["Communion"], shows["Amazing Grace"].Tags.ToArray());
        Assert.Equal(["Morning"], shows["Morning Light"].Tags.ToArray());
        var chorus = Assert.Single(shows["Morning Light"].Slides, s => s.Label == "Chorus");
        Assert.Equal("pink", chorus.LabelColor); // SHOW-009: a chosen color beside the automatic ones
        Assert.All(shows.Values.SelectMany(s => s.Slides).Where(s => s != chorus), s => Assert.Null(s.LabelColor));
    }

    [Fact]
    public void SCR_021_AS_01_the_sample_has_the_KJV_extract_a_Scripture_Template_and_a_Scripture_reading_slot()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var bible = library.Bibles.Load(SampleLibrary.BibleId)!.Result.Value!;
        Assert.Equal(("KJV (sample)", "KJV"), (bible.Name, bible.Abbreviation));
        Assert.True(File.Exists(BibleFiles.XmlPath(library.Layout, bible.Id)));

        var scripture = library.Categories.Load().Result.Value!.Categories.Single(c => c.Id == BuiltInCategories.ScriptureId);
        var template = library.Templates.Load(scripture.DefaultTemplateId!.Value)!.Result.Value!;
        Assert.NotNull(TemplateBoxes.Find(template, "reference"));

        var slot = library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!.Items.OfType<ScriptureItem>().Single();
        Assert.Equal(SampleLibrary.ScriptureReadingId, slot.Id);
        Assert.Equal(("Scripture reading", "Rom 8:28-39", bible.Id.ToString()), (slot.Scripture.Label, slot.Scripture.Reference, slot.Scripture.BibleId));
        Assert.True(slot.Scripture.ShowVerseNumbers && slot.Scripture.ShowReferenceLine);

        var empty = library.ServiceTemplates.Load(SampleLibrary.ServiceTemplateId)!.Result.Value!.Items.OfType<ScriptureItem>().Single();
        Assert.Equal(("Scripture reading", ""), (empty.Scripture.Label, empty.Scripture.Reference));
    }

    [Fact]
    public void SLD_024_the_sample_library_has_a_left_aligned_sermon_outline_with_a_numbered_list_bullets_and_an_underline()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var outline = library.Shows.Load(SampleLibrary.SermonOutlineId)!.Result.Value!;
        var box = outline.Slides[1].TextBoxes[0];
        var paragraphs = box.Content.Paragraphs;

        Assert.Equal(HorizontalAlign.Left, box.HAlign);
        Assert.Contains(paragraphs, p => p is { List: ListKind.Number, Indent: 1 });
        Assert.Contains(paragraphs, p => p is { List: ListKind.Bullet, Indent: 2 });
        Assert.Contains(paragraphs.SelectMany(p => p.Inlines), i => i.Format?.Underline == true);
    }

    [Fact]
    public void SLD_030_the_sermon_outline_title_slide_has_the_sample_logo_as_a_picture_in_the_top_right_corner()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var outline = library.Shows.Load(SampleLibrary.SermonOutlineId)!.Result.Value!;
        var picture = Assert.Single(outline.Slides[0].PictureBoxes);

        Assert.Equal(library.Settings.Load().Result.Value!.LogoPath, picture.MediaPath);
        Assert.True(File.Exists(picture.MediaPath.ResolveUnder(temp.Path)));
        Assert.True(picture.Geometry.X > 0.5 && picture.Geometry.Y < 0.2, picture.Geometry.ToString());
        Assert.Equal(BackgroundFit.Fit, picture.Fit);
        Assert.Empty(outline.Slides[1].PictureBoxes);
    }

    [Fact]
    public void VAR_009_VAR_010_the_sample_library_lists_its_variables_and_its_service_fills_the_catechism_with_line_breaks()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var settings = library.Settings.Load().Result.Value!;
        var service = library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;
        var catechism = library.Shows.Load(SampleLibrary.CatechismId)!.Result.Value!;

        Assert.Equal(["preacher", "catechismQuestion", "catechismAnswer"], settings.Variables.Select(d => d.Name).ToArray());
        Assert.Equal(["Pastor Sam", "Pastor Lee"], settings.Variables[0].Choices.ToArray());
        Assert.Equal(VariableKind.LongText, settings.Variables[2].Kind);
        Assert.Equal(2, catechism.Slides.Single().TextBoxes.Length);
        Assert.Contains(service.Items, i => i is ShowReferenceItem r && r.ShowId == SampleLibrary.CatechismId);
        Assert.Contains('\n', service.Variables.Single(v => v.Name == "catechismAnswer").Value);
    }

    [Fact]
    public void LIB_003_every_media_path_in_the_sample_library_exists_inside_the_library()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var settings = library.Settings.Load().Result.Value!;
        var paths = library.Templates.LoadAll()
            .Select(t => t.Result.Value!.Background.MediaPath)
            .Append(settings.LogoPath)
            .OfType<LibraryRelativePath>()
            .ToList();

        Assert.Equal(3, paths.Count); // two backgrounds and the logo
        Assert.All(paths, p => Assert.True(File.Exists(p.ResolveUnder(temp.Path)), p.Value));
        Assert.Contains(temp.Files(), f => f.EndsWith("background-4x3.jpg", StringComparison.Ordinal)); // the S2-5 Fit/Fill/Stretch check
    }

    [Fact]
    public void LIVE_017_the_sample_service_has_every_item_status_the_service_view_shows()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);
        var shows = library.Shows.LoadAll().Select(f => f.Result.Value!).ToDictionary(s => s.Id);
        var service = library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;

        var items = service.Items;
        Assert.Contains(items, i => i is ShowReferenceItem r && !shows.ContainsKey(r.ShowId)); // Missing show (SVC-026)
        Assert.Contains(items, i => i is PlaceholderItem); // Empty Placeholder (SVC-034)
        Assert.Contains(items, i => i is ShowCopyItem); // Modified for this Service (SVC-022)
        Assert.Contains(items, i => i is ShowReferenceItem { SkippedSlideIds.Length: > 0 }); // a Skipped slide (LIVE-017)
        Assert.Contains(items, i => i is ShowReferenceItem r && shows.TryGetValue(r.ShowId, out var s) && s.Audio is { Cues.Length: > 0 }); // a cued song
        Assert.Contains(shows.Values, s => s.Kind == ShowKind.Presentation);
        Assert.NotEmpty(service.Variables);
    }

    [Fact]
    public void LIB_006_writing_the_sample_into_a_library_that_already_has_it_overwrites_nothing()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);
        var service = library.Services.Load(SampleLibrary.ServiceId)!;
        library.Services.Save(service.Result.Value! with { Name = "Changed by hand" }, service.Stamp);

        var problems = SampleLibrary.Write(library);

        Assert.NotEmpty(problems);
        Assert.Equal("Changed by hand", library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!.Name);
    }

    [Fact]
    public void SVC_030_SVC_036_the_sample_library_has_the_sunday_morning_service_template_with_filtered_placeholders_and_empty_variables()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var template = library.ServiceTemplates.Load(SampleLibrary.ServiceTemplateId)!.Result.Value!;
        var categories = library.Categories.Load().Result.Value!.Categories;
        var liturgy = categories.Single(c => c.Name == "Communion liturgy").Id;

        Assert.Equal("Sunday Morning", template.Name);
        Assert.Equal(
            ["Opening song", "Hymn", "Communion liturgy", "Response song", "Sermon"],
            template.Items.OfType<PlaceholderItem>().Select(p => p.Placeholder.Label));
        Assert.Equal(ShowKind.Song, template.Items.OfType<PlaceholderItem>().First().Placeholder.KindFilter);
        Assert.Equal(liturgy, template.Items.OfType<PlaceholderItem>().Single(p => p.Placeholder.Label == "Communion liturgy").Placeholder.CategoryFilter);
        Assert.Equal(["preacher", "sermonTitle", "catechismQuestion", "catechismAnswer"], template.Variables.Select(v => v.Name));
        Assert.All(template.Variables, v => Assert.Equal("", v.Value)); // VAR-004
        Assert.Equal(2, library.Shows.LoadAll().Count(f => f.Result.Value!.CategoryId == liturgy));
    }

    [Fact]
    public void TMR_001_TMR_009_the_sample_library_has_two_timers_and_a_service_countdown_show_first_in_the_service_and_its_template()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        SampleLibrary.Write(library);

        var timers = library.Settings.Load().Result.Value!.Timers;
        Assert.Equal(["ServiceStart", "FiveMinutes"], timers.Select(t => t.Name));
        Assert.Equal(
            new CountdownTimer
            {
                Name = "ServiceStart",
                Type = TimerType.CountdownToClockTime,
                TargetClockTime = new TimeOnly(10, 30),
                EndBehavior = TimerEndBehavior.HoldAtZero,
                WarningThresholdSeconds = 60,
                WarningColorHex = "#FF0000",
                AutoStartOnDisplay = true,
            },
            timers[0]);
        Assert.Equal(TimeSpan.FromMinutes(5), timers[1].Duration);

        var show = library.Shows.Load(SampleLibrary.ServiceCountdownId)!.Result.Value!;
        Assert.Equal("Service countdown", show.Title);
        Assert.Equal(3, show.Slides.Length); // the countdown and two announcements (AS-04)
        Assert.All(show.Slides, slide =>
        {
            Assert.Contains(slide.TextBoxes, b => b.Content.Paragraphs.SelectMany(p => p.Inlines).OfType<TokenRun>().Any(t => t.Token is TimerToken { Name: "ServiceStart" }));
            Assert.All(slide.TextBoxes, b => Assert.True(TokenRules.TimerIsAlone(b.Content))); // TMR-009
        });

        var first = (ShowReferenceItem)library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!.Items[0];
        var templateFirst = (ShowReferenceItem)library.ServiceTemplates.Load(SampleLibrary.ServiceTemplateId)!.Result.Value!.Items[0];
        Assert.Equal(show.Id, first.ShowId);
        Assert.Equal(show.Id, templateFirst.ShowId);
    }

    [Fact]
    public void AS_04_ACT_001_ACT_023_the_sample_countdown_loops_every_8_seconds_and_the_service_jumps_to_welcome_when_service_start_expires()
    {
        using var temp = new TempFolder();
        var library = new FolderLibrary(temp.Path);
        Assert.Empty(SampleLibrary.Write(library)); // storage refuses triggers not allowed at their level

        var show = library.Shows.Load(SampleLibrary.ServiceCountdownId)!.Result.Value!;
        Assert.Equal([8.0, 8.0], show.Slides.Take(2).Select(s => ActionEditing.AutoAdvanceSeconds(s)));
        var back = Assert.Single(show.Slides[2].Actions);
        Assert.Equal((new SlideDisplayed() as ActionTrigger, TimeSpan.FromSeconds(8)), (back.Trigger, back.Delay));
        Assert.Equal(new SlideTarget(show.Slides[0].Id), Assert.IsType<GoToSlide>(Assert.Single(back.Commands)).Target); // within this Show

        var service = library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;
        var jump = Assert.Single(service.Actions);
        Assert.Equal(new TimerExpired { TimerName = "ServiceStart" }, jump.Trigger);
        Assert.Equal(TimeSpan.Zero, jump.Delay);
        var welcome = Assert.IsType<ShowReferenceItem>(service.Items.Single(i => i.Id == Assert.IsType<GoToItem>(Assert.Single(jump.Commands)).ItemId));
        Assert.Equal("Welcome", library.Shows.Load(welcome.ShowId)!.Result.Value!.Title);
    }
}
