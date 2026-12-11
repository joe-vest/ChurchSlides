using ChurchSlides.App.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Service Editor's Scripture panel and Scripture rows (C7.2b; decisions 9, 10, 12, 14). The sample Service's
/// "Scripture reading" slot holds <c>Rom 8:28-39</c> from "KJV (sample)" without slides; a fake measure stands in for
/// the App's: a box holds 250 characters.
/// </summary>
public sealed class ServiceScriptureTests : IDisposable
{
    private const int Capacity = 250;

    private readonly ServicesHarness h = new();
    private readonly string local = Path.Combine(Path.GetTempPath(), "churchslides-scripture-" + Guid.NewGuid().ToString("N"));

    public ServiceScriptureTests() => Store = new LocalSettingsStore(new LocalDataPaths(local));

    public void Dispose()
    {
        h.Dispose();
        try { Directory.Delete(local, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private LocalSettingsStore Store { get; }

    private static IEnumerable<Id<SlideTextBox>?> Overflowing(RenderModel model) =>
        model.TextBoxes.Where(b => b.Paragraphs.SelectMany(p => p.Runs).OfType<RenderTextRun>().Sum(r => r.Text.Length) > Capacity).Select(b => b.SourceId);

    private ScriptureEditing Editing() =>
        new(() => ScriptureSources.For(h.Loaded, h.Library.Layout, Path.Combine(local, "cache"), Overflowing), Store);

    private ServiceEditorViewModel Editor()
    {
        var vm = h.Edit(scripture: Editing());
        Assert.True(vm.SelectItem(SampleLibrary.ScriptureReadingId));
        return vm;
    }

    private static ScriptureItem Reading(ServiceEditorViewModel vm) =>
        Assert.IsType<ScriptureItem>(vm.Service.Items.Single(i => i.Id == SampleLibrary.ScriptureReadingId));

    private ServiceEditorItemRow Row(ServiceEditorViewModel vm) => vm.Items.Single(r => r.ItemId == SampleLibrary.ScriptureReadingId);

    /// <summary>The slot with its slides made, as Create sample Library leaves it.</summary>
    private ServiceEditorViewModel Generated()
    {
        var vm = Editor();
        vm.Scripture.Regenerate();
        Assert.NotNull(Reading(vm).Generated);
        return vm;
    }

    // ---- Rows (decision 10) ----

    [Fact]
    public void SCR_021_an_empty_slot_shows_its_label_as_an_Empty_Placeholder_and_Scripture_without_one()
    {
        var vm = Editor();
        vm.Scripture.Reference = "";

        Assert.Equal(("Scripture reading", "Scripture", "Empty Placeholder"), (Row(vm).Title, Row(vm).Kind, Row(vm).Status));
        Assert.Null(Row(vm).FillsNote);

        vm.Scripture.Label = "";
        Assert.Equal("Scripture", Row(vm).Title);
    }

    [Fact]
    public void SCR_021_a_filled_slot_shows_its_passage_with_the_label_as_its_note()
    {
        var vm = Generated();

        Assert.Equal(("Romans 8:28–39", "Scripture", null), (Row(vm).Title, Row(vm).Kind, Row(vm).Status));
        Assert.Equal("for Scripture reading", Row(vm).FillsNote);
        Assert.NotEmpty(vm.Slides);
    }

    [Fact]
    public void SCR_006_a_reference_with_no_slides_shows_as_typed_and_Not_generated()
    {
        var vm = Editor();

        Assert.Equal(("Rom 8:28-39", "Not generated"), (Row(vm).Title, Row(vm).Status));
    }

    // ---- The panel (decision 9) ----

    [Fact]
    public void SCR_008_selecting_a_Scripture_Item_shows_the_panel_with_its_settings()
    {
        var vm = Editor();

        Assert.True(vm.IsScriptureSelected);
        var panel = vm.Scripture;
        Assert.Equal(("Scripture reading", "Rom 8:28-39"), (panel.Label, panel.Reference));
        Assert.Equal(SampleLibrary.BibleId.ToString(), panel.Bible!.Value);
        Assert.Equal("KJV (sample)", panel.Bible.Name);
        Assert.Null(panel.Template!.Value); // the Scripture Category's default
        Assert.True(panel.ShowVerseNumbers && panel.ShowReferenceLine);
        Assert.Null(panel.Notice);

        vm.ItemIndex = 0;
        Assert.False(vm.IsScriptureSelected);
    }

    [Fact]
    public void SCR_008_SCR_010_a_new_reference_makes_the_slides_as_one_undo_step()
    {
        var vm = Editor();

        vm.Scripture.Reference = "Rom 8:28-30";

        Assert.Equal("Romans 8:28–30", Reading(vm).Generated!.Title);
        Assert.Null(vm.Scripture.Error);
        Assert.True(vm.IsDirty);
        vm.Undo();
        Assert.Equal("Rom 8:28-39", Reading(vm).Scripture.Reference);
        Assert.Null(Reading(vm).Generated);
        Assert.Equal("Rom 8:28-39", vm.Scripture.Reference);
    }

    [Fact]
    public void SCR_006_a_bad_reference_is_kept_as_typed_with_the_error_beside_it_and_the_old_slides_stay()
    {
        var vm = Generated();
        var slides = Reading(vm).Generated;

        vm.Scripture.Reference = "Jhon 3:16";

        Assert.Equal("No book called 'Jhon'.", vm.Scripture.Error);
        Assert.Equal("Jhon 3:16", vm.Scripture.Reference);
        Assert.Same(slides, Reading(vm).Generated);

        vm.Scripture.Reference = "Rom 8:31";
        Assert.Null(vm.Scripture.Error);
    }

    [Fact]
    public void SCR_012_SCR_021_a_label_change_never_regenerates()
    {
        var vm = Generated();
        var slides = Reading(vm).Generated;

        vm.Scripture.Label = "Sermon text";

        Assert.Equal("Sermon text", Reading(vm).Scripture.Label);
        Assert.Same(slides, Reading(vm).Generated);
        Assert.Empty(h.Prompts.Asked);
    }

    [Fact]
    public void SCR_009_SCR_010_the_switches_and_the_Template_regenerate()
    {
        var vm = Generated();

        vm.Scripture.ShowVerseNumbers = false;
        Assert.False(Reading(vm).Scripture.ShowVerseNumbers);
        vm.Scripture.ShowReferenceLine = false;
        Assert.False(Reading(vm).Scripture.ShowReferenceLine);

        var plain = vm.Scripture.TemplateChoices.First(c => c.Value is not null);
        var before = Reading(vm).Generated!.Id;
        vm.Scripture.Template = plain;
        Assert.Equal(plain.Value, Reading(vm).Scripture.TemplateId);
        Assert.NotEqual(before, Reading(vm).Generated!.Id);
        Assert.Empty(h.Prompts.Asked); // nothing was edited by hand
    }

    [Fact]
    public void TPL_014_a_deleted_Template_shows_as_missing_until_the_default_is_chosen()
    {
        var vm = Generated();
        vm.Scripture.Template = vm.Scripture.TemplateChoices.Single(c => c.Name == "Plain");
        var plain = vm.Scripture.Template!.Value!.Value;
        Assert.DoesNotContain(vm.Scripture.TemplateChoices, c => c.Name.StartsWith("Missing", StringComparison.Ordinal));

        h.Loaded.Remove(plain);

        Assert.Equal($"Missing Template ({ScripturePanelViewModel.CategoryDefault} is used)", vm.Scripture.TemplateChoices[^1].Name);
        Assert.Equal(plain, vm.Scripture.Template!.Value);

        vm.Scripture.Template = vm.Scripture.TemplateChoices[0];

        Assert.Null(Reading(vm).Scripture.TemplateId);
        Assert.Null(Reading(vm).Generated!.DefaultTemplateId);
        Assert.DoesNotContain(vm.Scripture.TemplateChoices, c => c.Name.StartsWith("Missing", StringComparison.Ordinal));
    }

    [Fact]
    public void SCR_012_regenerating_edited_slides_asks_first_and_Cancel_keeps_the_old_value()
    {
        var vm = Generated();
        EditByHand(vm);
        var slides = Reading(vm).Generated;

        h.Prompts.Confirms.Enqueue(false);
        vm.Scripture.Reference = "Rom 8:28-30";

        Assert.Equal([ScripturePanelViewModel.RegenerateQuestion], h.Prompts.Asked);
        Assert.Equal("Rom 8:28-39", vm.Scripture.Reference);
        Assert.Equal("Rom 8:28-39", Reading(vm).Scripture.Reference);
        Assert.Same(slides, Reading(vm).Generated);

        h.Prompts.Confirms.Enqueue(true);
        vm.Scripture.ShowVerseNumbers = false;

        Assert.False(Reading(vm).SlidesEdited);
        Assert.NotSame(slides, Reading(vm).Generated);
    }

    [Fact]
    public void SCR_001_SVC_002_a_missing_Bible_is_named_and_choosing_one_remembers_it_on_this_computer()
    {
        var vm = Editor();
        var service = vm.Service;
        h.ChangedElsewhere(service with
        {
            Items = [.. service.Items.Select(i => i is ScriptureItem s ? s with { Scripture = s.Scripture with { BibleId = Guid.NewGuid().ToString() } } : i)],
        });
        vm.SelectItem(SampleLibrary.ScriptureReadingId);

        Assert.Null(vm.Scripture.Bible);
        Assert.Equal(ScriptureItems.BibleMissing, vm.Scripture.Notice);

        vm.Scripture.Bible = vm.Scripture.BibleChoices.Single();

        Assert.Equal(SampleLibrary.BibleId.ToString(), Reading(vm).Scripture.BibleId);
        Assert.Equal(SampleLibrary.BibleId.ToString(), Store.Load().LastBibleId);
        Assert.Null(vm.Scripture.Notice);
        Assert.NotNull(Reading(vm).Generated);
    }

    [Fact]
    public void SVC_021_LIVE_043_skip_is_disabled_with_the_reason_on_a_reading()
    {
        var vm = Generated();

        Assert.NotEmpty(vm.Slides);
        Assert.False(vm.CanSkip);
        Assert.Equal(SkipRules.ScriptureReason, vm.SkipToolTip);
    }

    // ---- Add Scripture (decision 14) ----

    [Fact]
    public void SVC_002_Add_Scripture_adds_an_empty_slot_after_the_selection_with_the_Bible_of_the_nearest_one_above()
    {
        var vm = Editor();
        var at = vm.ItemIndex;

        vm.AddScripture();

        var added = Assert.IsType<ScriptureItem>(vm.SelectedItem);
        Assert.Equal(at + 1, vm.ItemIndex);
        Assert.Equal(("", "", SampleLibrary.BibleId.ToString()), (added.Scripture.Label, added.Scripture.Reference, added.Scripture.BibleId));
        Assert.True(added.Scripture.ShowVerseNumbers && added.Scripture.ShowReferenceLine);
        Assert.Null(added.Scripture.TemplateId);
        Assert.Equal(("Scripture", "Empty Placeholder"), (vm.Items[vm.ItemIndex].Title, vm.Items[vm.ItemIndex].Status));
        vm.Undo();
        Assert.DoesNotContain(vm.Service.Items, i => i.Id == added.Id);
    }

    [Fact]
    public void SVC_002_with_none_above_a_new_slot_takes_the_last_chosen_Bible_else_the_first_by_name()
    {
        var vm = h.Edit(scripture: Editing());
        vm.ItemIndex = 0;

        vm.AddScripture();

        Assert.Equal(SampleLibrary.BibleId.ToString(), Assert.IsType<ScriptureItem>(vm.SelectedItem).Scripture.BibleId); // the only one
    }

    // ---- Editing generated slides (decision 12) ----

    [Fact]
    public void SCR_011_Edit_slides_opens_the_generated_slides_and_the_first_change_marks_them_edited()
    {
        var vm = Generated();
        Assert.True(vm.CanEditSlides);

        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(vm.EditSlides());
        Assert.Equal(Reading(vm).Generated!.Id, opening.Target.Show.Id);
        Assert.False(vm.Scripture.CanEdit); // closed first, as for any copy editor
        Assert.Equal(ServiceEditorViewModel.CopyOpenReason, vm.Scripture.CanEditToolTip);

        var show = opening.Target.Show;
        opening.Target.Change(show with { Slides = [show.Slides[0] with { Label = "Mine" }, .. show.Slides[1..]] });

        var item = Reading(vm);
        Assert.True(item.SlidesEdited);
        Assert.Equal("Mine", item.Generated!.Slides[0].Label);
        Assert.Equal(show.Id, item.Generated.Id);

        opening.Target.Close();
        Assert.True(vm.Scripture.CanEdit);
    }

    [Fact]
    public void SCR_011_an_empty_slot_has_no_slides_to_edit()
    {
        var vm = Editor();
        vm.Scripture.Reference = "";

        Assert.False(vm.CanEditSlides);
        Assert.Null(vm.EditSlides());
    }

    /// <summary>A change to the generated slides through Edit slides…, then the Show Editor closed.</summary>
    private static void EditByHand(ServiceEditorViewModel vm)
    {
        var target = Assert.IsType<SlideEditOpening.ServiceCopy>(vm.EditSlides()).Target;
        var show = target.Show;
        target.Change(show with { Slides = [show.Slides[0] with { Label = "Mine" }, .. show.Slides[1..]] });
        target.Close();
        Assert.True(Reading(vm).SlidesEdited);
    }
}
