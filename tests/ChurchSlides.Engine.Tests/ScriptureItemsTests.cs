using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Storage.Samples;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Scripture Item changes (C7.2 decisions 9 and 14).</summary>
public sealed class ScriptureItemsTests : IDisposable
{
    private readonly ScriptureTestBible bible = new((1, 1, "One."), (1, 2, "Two."), (1, 3, "Three."));

    public void Dispose() => bible.Dispose();

    private ScriptureSources Sources => bible.Sources();

    private ScriptureItem Filled(string reference = "Testbook 1:1-2")
    {
        var edit = ScriptureItems.SetReference(ScriptureItems.New("Sermon text", bible.Bible.Id.ToString()), reference, Sources);
        Assert.Null(edit.Error);
        return edit.Item;
    }

    [Fact]
    public void SVC_002_SCR_021_a_new_item_is_an_empty_labelled_slot_with_numbers_and_reference_line_on()
    {
        var item = ScriptureItems.New(" Old Testament reading ", "esv");

        Assert.Equal("Old Testament reading", item.Scripture.Label);
        Assert.Equal(("esv", ""), (item.Scripture.BibleId, item.Scripture.Reference));
        Assert.True(item.Scripture.ShowVerseNumbers && item.Scripture.ShowReferenceLine);
        Assert.Null(item.Scripture.TemplateId);
        Assert.Null(item.Generated);
    }

    [Fact]
    public void SCR_008_setting_a_reference_makes_the_slides()
    {
        var item = Filled();

        Assert.Equal("Testbook 1:1–2", item.Generated!.Title);
        Assert.Equal("Testbook 1:1-2", item.Scripture.Reference);
    }

    public static TheoryData<string> Changes() => ["reference", "bible", "template", "numbers", "reference line", "regenerate"];

    [Theory]
    [MemberData(nameof(Changes))]
    public void SCR_012_a_changed_setting_regenerates_and_clears_SlidesEdited(string change)
    {
        var edited = Filled() with { SlidesEdited = true };
        var before = edited.Generated!.Slides[0].Id;

        var after = (change switch
        {
            "reference" => ScriptureItems.SetReference(edited, "Testbook 1:1-3", Sources),
            "bible" => ScriptureItems.SetBible(edited, bible.Bible.Id.ToString(), Sources),
            "template" => ScriptureItems.SetTemplate(edited, ScriptureTestBible.ScriptureTemplateId, Sources),
            "numbers" => ScriptureItems.SetVerseNumbers(edited, false, Sources),
            "reference line" => ScriptureItems.SetReferenceLine(edited, false, Sources),
            _ => ScriptureItems.Regenerate(edited, Sources),
        }).Item;

        Assert.False(after.SlidesEdited);
        Assert.NotEqual(before, after.Generated!.Slides[0].Id);
    }

    [Fact]
    public void SCR_012_SCR_021_a_label_change_never_regenerates()
    {
        var edited = Filled() with { SlidesEdited = true };

        var after = ScriptureItems.SetLabel(edited, " New Testament reading ");

        Assert.Equal("New Testament reading", after.Scripture.Label);
        Assert.Same(edited.Generated, after.Generated);
        Assert.True(after.SlidesEdited);
    }

    [Fact]
    public void SCR_006_a_bad_reference_keeps_the_old_slides_and_the_text_as_typed_and_gives_the_parsers_error()
    {
        var item = Filled();

        var edit = ScriptureItems.SetReference(item, "Jhon 3:16", Sources);

        Assert.Equal("No book called 'Jhon'.", edit.Error);
        Assert.Equal("Jhon 3:16", edit.Item.Scripture.Reference);
        Assert.Same(item.Generated, edit.Item.Generated);
    }

    [Fact]
    public void SCR_006_a_Bible_not_in_the_Library_is_an_error_that_keeps_the_slides()
    {
        var item = Filled();

        var edit = ScriptureItems.SetBible(item, I<Bible>(99).ToString(), Sources);

        Assert.Equal(ScriptureItems.BibleMissing, edit.Error);
        Assert.Same(item.Generated, edit.Item.Generated);
    }

    [Fact]
    public void SCR_006_a_Bible_file_that_hasnt_arrived_is_an_error()
    {
        var sources = Sources with { OpenBible = _ => new BibleCacheResult(null, BibleCache.NotArrived) };

        var edit = ScriptureItems.SetReference(ScriptureItems.New("", bible.Bible.Id.ToString()), "Testbook 1:1", sources);

        Assert.Equal("The Bible file hasn't arrived yet.", edit.Error);
        Assert.Null(edit.Item.Generated);
    }

    [Fact]
    public void SCR_021_emptying_the_reference_leaves_no_slides_and_no_error()
    {
        var edit = ScriptureItems.SetReference(Filled() with { SlidesEdited = true }, "  ", Sources);

        Assert.Null(edit.Error);
        Assert.Null(edit.Item.Generated);
        Assert.False(edit.Item.SlidesEdited);
        Assert.Equal("", edit.Item.Scripture.Reference);
    }

    [Fact]
    public void SCR_010_a_Template_without_a_reference_box_is_reported_with_the_slides()
    {
        var edit = ScriptureItems.SetReference(ScriptureItems.New("", bible.Bible.Id.ToString()), "Testbook 1:1", bible.Sources(withReferenceBox: false));

        Assert.Null(edit.Error);
        Assert.True(edit.NoReferenceBox);
        Assert.NotNull(edit.Item.Generated);
    }

    // ---- SVC-002: the Bible of a new Scripture Item (decision 14) ----

    private static readonly Bible Esv = new() { Id = I<Bible>(1), Name = "ESV", Abbreviation = "ESV" };
    private static readonly Bible Kjv = new() { Id = I<Bible>(2), Name = "KJV", Abbreviation = "KJV" };
    private static readonly Bible Amp = new() { Id = I<Bible>(3), Name = "Amplified", Abbreviation = "AMP" };

    private static Service ServiceOf(params ServiceItem[] items) => new() { Id = I<Service>(1), Name = "S", Items = [.. items] };

    private static ScriptureItem Slot(Bible bible) => ScriptureItems.New("", bible.Id.ToString());

    private static ShowReferenceItem Song() => new() { Id = Id<ServiceItem>.New(), ShowId = I<Show>(1) };

    [Fact]
    public void SVC_002_a_new_item_takes_the_Bible_of_the_nearest_Scripture_Item_above_it()
    {
        var service = ServiceOf(Slot(Esv), Song(), Slot(Kjv), Song(), Slot(Esv));

        Assert.Equal(Kjv.Id.ToString(), ScriptureItems.DefaultBible(service, 4, Amp.Id.ToString(), [Amp, Esv, Kjv]));
        Assert.Equal(Esv.Id.ToString(), ScriptureItems.DefaultBible(service, 5, null, [Amp, Esv, Kjv]));
    }

    [Fact]
    public void SVC_002_with_none_above_it_takes_the_last_chosen_else_the_first_by_name()
    {
        var service = ServiceOf(Song(), Slot(Kjv));

        Assert.Equal(Esv.Id.ToString(), ScriptureItems.DefaultBible(service, 1, Esv.Id.ToString(), [Esv, Kjv, Amp]));
        Assert.Equal(Amp.Id.ToString(), ScriptureItems.DefaultBible(service, 0, null, [Esv, Kjv, Amp]));
    }

    [Fact]
    public void SVC_002_Bibles_no_longer_in_the_Library_are_passed_over()
    {
        var service = ServiceOf(Slot(Kjv), Song());

        Assert.Equal(Amp.Id.ToString(), ScriptureItems.DefaultBible(service, 2, I<Bible>(99).ToString(), [Esv, Amp]));
        Assert.Null(ScriptureItems.DefaultBible(service, 2, Esv.Id.ToString(), []));
    }

    [Fact]
    public void SCR_008_LIB_004_generating_the_missing_slides_fills_the_sample_Services_Scripture_reading_on_disk()
    {
        using var lib = new TestLibrary();
        Assert.Empty(SampleLibrary.Write(lib.Library));

        var problems = ScriptureItems.GenerateMissing(lib.Library, Path.Combine(lib.Root, "cache"), _ => []);

        Assert.Empty(problems);
        var saved = lib.Library.Services.Load(SampleLibrary.ServiceId)!.Result.Value!;
        var reading = Assert.IsType<ScriptureItem>(saved.Items.Single(i => i.Id == SampleLibrary.ScriptureReadingId));
        Assert.Equal("Romans 8:28–39", reading.Generated!.Title);
        Assert.False(reading.SlidesEdited);
        // An empty slot stays empty (the Service Template's): nothing to generate.
        var template = lib.Library.ServiceTemplates.LoadAll().Single().Result.Value!;
        Assert.All(template.Items.OfType<ScriptureItem>(), s => Assert.Null(s.Generated));
    }

    // ---- What the pre-service check asks (C11.2 decision 5) ----

    private ScriptureSpec Spec(string reference) => new() { Label = "", BibleId = bible.Bible.Id.ToString(), Reference = reference };

    [Fact]
    public void CHK_001_ReferenceErrors_tells_an_unreadable_reference_from_a_readable_one_and_opens_the_Bible_once()
    {
        var opened = 0;
        var errors = ScriptureItems.ReferenceErrors(Sources with { OpenBible = _ => { opened++; return new BibleCacheResult(bible.Cache, null); } });

        Assert.Equal(0, opened);
        Assert.Null(errors(Spec("Testbook 1:1-2")));
        Assert.NotNull(errors(Spec("Jhon 3:16")));
        Assert.Equal(1, opened);
    }

    [Fact]
    public void CHK_001_ReferenceErrors_doesnt_blame_the_reference_for_a_Bible_that_cant_be_opened()
    {
        Assert.Null(ScriptureItems.ReferenceErrors(Sources with { OpenBible = _ => new BibleCacheResult(null, BibleCache.NotArrived) })(Spec("Jhon 3:16")));
        Assert.Null(ScriptureItems.ReferenceErrors(Sources with { FindBible = _ => null })(Spec("Jhon 3:16")));
    }
}
