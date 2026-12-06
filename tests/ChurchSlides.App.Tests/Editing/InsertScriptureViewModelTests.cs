using System.Windows.Threading;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Tests.Services;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>
/// Insert Scripture in the Show Editor and its dialog (C7.3 decisions 5, 7, 8; SCR-022) against the sample Library:
/// "KJV (sample)" holds Rom 8:28-39, the Scripture Category's default is the sample "Scripture" Template, and a fake
/// measure lets a box hold 250 characters.
/// </summary>
public sealed class InsertScriptureViewModelTests : IDisposable
{
    private const int Capacity = 250;
    private const int Welcome = 1;
    private const string Romans = "Rom 8:28-39";

    private readonly ServicesHarness h = new();
    private readonly FakePrompts prompts = new();
    private readonly string local = Path.Combine(Path.GetTempPath(), "churchslides-insert-scripture-" + Guid.NewGuid().ToString("N"));

    public InsertScriptureViewModelTests() => Store = new LocalSettingsStore(new LocalDataPaths(local));

    public void Dispose()
    {
        h.Dispose();
        try { Directory.Delete(local, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private LocalSettingsStore Store { get; }

    private static IEnumerable<Id<SlideTextBox>?> Overflowing(RenderModel model) =>
        model.TextBoxes.Where(b => b.Paragraphs.SelectMany(p => p.Runs).OfType<RenderTextRun>().Sum(r => r.Text.Length) > Capacity).Select(b => b.SourceId);

    private ScriptureEditing Editing(LoadedLibrary? loaded = null) =>
        new(() => ScriptureSources.For(loaded ?? h.Loaded, h.Library.Layout, Path.Combine(local, "cache"), Overflowing), Store);

    private ShowEditorViewModel Outline(int slideIndex = 0)
    {
        var session = ShowEditSession.Open(h.Library, h.Drafts, SampleLibrary.SermonOutlineId, h.Clock, null, out var problem)
                      ?? throw new InvalidOperationException(problem);
        return new ShowEditorViewModel(new CatalogShowTarget(session), h.Loaded, prompts, slideIndex: slideIndex, scripture: Editing());
    }

    private InsertScriptureViewModel Dialog(LoadedLibrary? loaded = null) =>
        new(h.ShowTitled("Sermon outline"), loaded ?? h.Loaded, Editing(loaded));

    /// <summary>Types <paramref name="reference"/> and presses Insert, as the operator does.</summary>
    private static Func<InsertScriptureViewModel, bool> Type(string reference) => d =>
    {
        d.Reference = reference;
        return d.Insert();
    };

    private static string[] Labels(Show show) => [.. show.Slides.Select(s => s.Label)];

    // ---- The Show Editor (decision 5) ----

    [Fact]
    public void SCR_022_InsertScripture_inserts_after_the_selected_slide_and_selects_the_first()
    {
        var vm = Outline(slideIndex: 0);
        var before = Labels(vm.Show);
        prompts.ScriptureDialogs.Enqueue(Type(Romans));

        vm.InsertScripture();

        var labels = Labels(vm.Show);
        var inserted = labels.Length - before.Length;
        Assert.True(inserted > 1);
        Assert.Equal(before[0], labels[0]);
        Assert.StartsWith("Romans 8:28", labels[1], StringComparison.Ordinal);
        Assert.Equal(before[1..], labels[(1 + inserted)..]);
        Assert.Equal(1, vm.SlideIndex);
        Assert.All(vm.Show.Slides.Skip(1).Take(inserted), s => Assert.NotNull(s.TemplateOverrideId));
        Assert.True(vm.IsDirty);
    }

    [Fact]
    public void SCR_022_InsertScripture_in_an_empty_Show_puts_them_first()
    {
        var vm = Outline();
        while (vm.HasSlides) vm.DeleteSlide();
        prompts.ScriptureDialogs.Enqueue(Type("Rom 8:28"));

        vm.InsertScripture();

        Assert.Equal(["Romans 8:28"], Labels(vm.Show));
        Assert.Equal(0, vm.SlideIndex);
    }

    [Fact]
    public void SCR_022_InsertScripture_is_one_undo_step()
    {
        var vm = Outline();
        var before = Labels(vm.Show);
        prompts.ScriptureDialogs.Enqueue(Type(Romans));
        vm.InsertScripture();
        var after = Labels(vm.Show);

        vm.Undo();
        Assert.Equal(before, Labels(vm.Show));

        vm.Redo();
        Assert.Equal(after, Labels(vm.Show));
    }

    [Fact]
    public void SCR_022_Cancel_changes_nothing()
    {
        var vm = Outline();
        var before = vm.Show;
        prompts.ScriptureDialogs.Enqueue(d =>
        {
            d.Reference = Romans;
            return false;
        });

        vm.InsertScripture();

        Assert.Same(before, vm.Show);
        Assert.False(vm.CanUndo);
        Assert.Null(Store.Load().LastBibleId);
    }

    [Fact]
    public void SCR_022_InsertScripture_is_off_without_the_Library_Bibles()
    {
        var session = ShowEditSession.Open(h.Library, h.Drafts, SampleLibrary.SermonOutlineId, h.Clock, null, out _)!;
        var vm = new ShowEditorViewModel(new CatalogShowTarget(session), h.Loaded, prompts);

        Assert.False(vm.CanInsertScripture);
        vm.InsertScripture();
        Assert.Empty(prompts.Asked);
        Assert.True(Outline().CanInsertScripture);
    }

    [Fact]
    public void SCR_022_InsertScripture_in_a_Service_copy_changes_the_Service_draft()
    {
        var editor = h.Edit();
        editor.ItemIndex = Welcome;
        var opening = Assert.IsType<SlideEditOpening.ServiceCopy>(editor.EditSlides(0));
        var copy = new ShowEditorViewModel(opening.Target, h.Loaded, prompts, scripture: Editing());
        var before = copy.Show.Slides.Length;
        prompts.ScriptureDialogs.Enqueue(Type("Rom 8:28"));

        copy.InsertScripture();

        var forked = Assert.IsType<ShowCopyItem>(editor.Service.Items[Welcome]);
        Assert.Equal(before + 1, forked.LocalShow.Slides.Length);
        Assert.Equal("Romans 8:28", forked.LocalShow.Slides[1].Label);
        Assert.True(editor.IsDirty);
        Assert.Equal(before, h.ShowTitled("Welcome").Slides.Length);
    }

    // ---- The dialog (decisions 7, 8) ----

    [Fact]
    public void SCR_022_Insert_is_disabled_with_an_empty_reference_or_no_Bibles_and_the_no_Bibles_text_shows()
    {
        var dialog = Dialog();
        Assert.False(dialog.CanInsert);
        Assert.Null(dialog.NoBiblesText);
        dialog.Reference = "  ";
        Assert.False(dialog.CanInsert);
        dialog.Reference = Romans;
        Assert.True(dialog.CanInsert);

        File.Delete(Path.Combine(h.Library.Layout.BiblesFolder, SampleLibrary.BibleId + ".json"));
        var none = Dialog(LoadedLibrary.Load(h.Library));
        none.Reference = Romans;

        Assert.Empty(none.BibleChoices);
        Assert.False(none.CanInsert);
        Assert.False(none.Insert());
        Assert.Equal(ScripturePanelViewModel.NoBibles, none.NoBiblesText);
    }

    [Fact]
    public void SCR_006_an_error_keeps_the_dialog_open_with_the_text_as_typed()
    {
        var vm = Outline();
        var before = vm.Show;
        InsertScriptureViewModel? seen = null;
        prompts.ScriptureDialogs.Enqueue(d =>
        {
            seen = d;
            return Type("Jhon 3:16")(d);
        });

        vm.InsertScripture();

        Assert.Equal("No book called 'Jhon'.", seen!.Error);
        Assert.Equal("Jhon 3:16", seen.Reference);
        Assert.Empty(seen.Slides);
        Assert.Same(before, vm.Show);

        seen.Reference = "John 3:16";
        Assert.Null(seen.Error); // typing clears it
    }

    [Fact]
    public void SCR_010_the_no_reference_box_note_follows_the_Reference_line_checkbox_and_the_Template()
    {
        var dialog = Dialog();
        Assert.Null(dialog.ReferenceBoxNote); // the sample Scripture Template has a reference box

        var noDefault = Dialog(WithoutScriptureDefault());
        Assert.Equal(ScripturePanelViewModel.NoReferenceBoxText, noDefault.ReferenceBoxNote);
        noDefault.ShowReferenceLine = false;
        Assert.Null(noDefault.ReferenceBoxNote);
    }

    [Fact]
    public void SCR_022_the_first_Bible_is_the_last_chosen_else_the_first_by_name()
    {
        var amplified = new Bible { Id = Id<Bible>.New(), Name = "Amplified", Abbreviation = "AMP" };
        Assert.True(h.Library.Bibles.Save(amplified, null).Succeeded);
        var loaded = LoadedLibrary.Load(h.Library);

        Assert.Equal("Amplified", Dialog(loaded).Bible?.Name);

        Store.Save(Store.Load() with { LastBibleId = SampleLibrary.BibleId.ToString() });
        Assert.Equal("KJV (sample)", Dialog(loaded).Bible?.Name);

        Store.Save(Store.Load() with { LastBibleId = Id<Bible>.New().ToString() });
        Assert.Equal("Amplified", Dialog(loaded).Bible?.Name);
    }

    [Fact]
    public void SCR_022_a_successful_Insert_saves_the_Bible_as_last_chosen()
    {
        var dialog = Dialog();
        dialog.Reference = Romans;

        Assert.True(dialog.Insert());

        Assert.NotEmpty(dialog.Slides);
        Assert.Equal(SampleLibrary.BibleId.ToString(), Store.Load().LastBibleId);
    }

    [Fact]
    public void SCR_022_the_dialog_window_opens_with_the_Bible_and_Insert_off_until_a_reference_is_typed() => Sta.Run(() =>
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var dialog = Dialog();
        var window = new InsertScriptureWindow(dialog) { Left = -20000, Top = -20000, ShowActivated = false };
        window.Show();
        Dispatching.Until(() => window.IsLoaded);

        Assert.Equal("Insert Scripture", window.Title);
        Assert.Equal("KJV (sample)", dialog.Bible?.Name);
        Assert.False(dialog.CanInsert);

        window.Close();
    });

    /// <summary>The sample Library with the Scripture Category's default Template taken away.</summary>
    private LoadedLibrary WithoutScriptureDefault()
    {
        var categories = h.Library.Categories.Load().Result.Value!;
        var changed = categories with
        {
            Categories = [.. categories.Categories.Select(c => c.Id == BuiltInCategories.ScriptureId ? c with { DefaultTemplateId = null } : c)],
        };
        Assert.True(h.Library.Categories.Save(changed, h.Library.Categories.Load().Stamp).Succeeded);
        return LoadedLibrary.Load(h.Library);
    }
}
