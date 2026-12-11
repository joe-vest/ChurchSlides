using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Templates;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Rendering;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests.Templates;

/// <summary>The Template editor's view-model against the sample Library in a temp folder (C3.1b).</summary>
public sealed class TemplateEditorViewModelTests : IDisposable
{
    private readonly TemplatesHarness h = new();

    public void Dispose() => h.Dispose();

    private void Run(string name, Action<TemplateEditorViewModel> test) => Sta.Run(() => test(h.OpenEditor(name)));

    private static string TextOf(RenderTextBox box) => string.Concat(box.Paragraphs.SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));

    private static RunStyle BodyStyle(TemplateEditorViewModel vm) => vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Paragraphs[0].Runs[0].Style;

    [Fact]
    public void TPL_001_opens_with_the_templates_boxes_and_the_first_selected() => Run("Hymns", vm =>
    {
        Assert.Equal(["Body", "Copyright"], vm.Boxes.Select(b => b.Name));
        Assert.True(vm.Boxes[1].IsCopyrightBox);
        Assert.Equal(0, vm.SelectedBoxIndex);
        Assert.Equal("Body", vm.SelectedBox!.Name);
        Assert.Equal(8, vm.X, 6);
        Assert.Equal(84, vm.Width, 6);
        Assert.False(vm.IsDirty);
        Assert.Equal("Template Editor: Hymns", vm.Title); // C5.2f
    });

    [Fact]
    public void TPL_001_the_preview_shows_each_content_box_by_name_and_the_copyright_box_filled_with_sample_metadata() => Run("Hymns", vm =>
    {
        var body = vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright);
        Assert.Equal("Body", TextOf(body));
        Assert.Equal(new RectRelative(0.08, 0.08, 0.84, 0.74), body.Geometry);
        var copyright = vm.PreviewModel.TextBoxes.Single(b => b.IsCopyright);
        Assert.StartsWith(TemplateEditorViewModel.SampleTitle, TextOf(copyright), StringComparison.Ordinal);
        Assert.Equal(vm.Template.Background, vm.PreviewModel.Background);
    });

    [Fact]
    public void TPL_001_editing_the_position_changes_the_draft_and_the_preview_and_is_clamped_inside_the_canvas() => Run("Hymns", vm =>
    {
        vm.Width = 50;
        vm.X = 20;
        Assert.Equal(new RectRelative(0.2, 0.08, 0.5, 0.74), vm.Template.Boxes[0].Geometry);
        Assert.Equal(new RectRelative(0.2, 0.08, 0.5, 0.74), vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Geometry);
        Assert.True(vm.IsDirty);
        Assert.Equal("Template Editor: Hymns ●", vm.Title);

        vm.X = 90; // 90 + 50 would leave the canvas
        Assert.Equal(50, vm.X, 6);
    });

    [Fact]
    public void TPL_001_the_size_is_shown_in_points_of_a_1080_line_screen() => Run("Hymns", vm =>
    {
        Assert.Equal(70.2, vm.FontSize, 6); // 0.065 of the height

        vm.FontSize = 96;
        Assert.Equal(0.088889, vm.Template.Boxes[0].Defaults.FontSizeRelative, 6);
        Assert.Equal(96, vm.FontSize, 6);
        Assert.Equal(0.088889, BodyStyle(vm).FontSize, 6);
    });

    [Fact]
    public void TPL_001_text_defaults_change_the_draft_and_the_preview() => Run("Hymns", vm =>
    {
        vm.ColorHex = "#FFD700";
        vm.Bold = true;
        vm.FontFamily = "Georgia";
        vm.HAlign = HorizontalAlign.Left;
        vm.VAlign = VerticalAlign.Top;
        vm.LineSpacing = 1.2;

        var defaults = vm.Template.Boxes[0].Defaults;
        Assert.Equal(("#FFD700", true, false, "Georgia"), (defaults.ColorHex, defaults.Bold, defaults.Italic, defaults.FontFamily));
        Assert.Equal((HorizontalAlign.Left, VerticalAlign.Top, 1.2), (defaults.HAlign, defaults.VAlign, defaults.LineSpacing));
        var style = BodyStyle(vm);
        Assert.Equal(("#FFD700", true, "Georgia"), (style.ColorHex, style.Bold, style.FontFamily));
    });

    [Fact]
    public void SLD_021e_template_editor_notes_a_box_font_not_installed() => Run("Hymns", vm =>
    {
        Assert.Null(vm.FontNote); // the sample's fonts are installed in the harness

        vm.FontFamily = "Gill Sans";
        Assert.Equal("⚠ Not installed on this computer", vm.FontNote);

        vm.FontFamily = vm.Template.Boxes[1].Defaults.FontFamily.ToUpperInvariant(); // matched ignoring case
        Assert.Null(vm.FontNote);

        vm.FontFamily = "Gill Sans";
        vm.Undo();
        Assert.Null(vm.FontNote);
    });

    [Fact]
    public void TPL_001_selecting_another_box_shows_its_fields() => Run("Hymns", vm =>
    {
        vm.SelectedBoxIndex = 1;
        Assert.Equal("Copyright", vm.SelectedBox!.Name);
        Assert.True(vm.IsCopyrightBox);
        Assert.Equal(87, vm.Y, 6);
        Assert.Equal("#D0D0D0", vm.ColorHex);
    });

    [Fact]
    public void TPL_001_add_box_adds_box_2_at_the_centre_and_selects_it() => Run("Hymns", vm =>
    {
        vm.AddBox();
        Assert.Equal(["Body", "Copyright", "box 2"], vm.Boxes.Select(b => b.Name));
        Assert.Equal("box 2", vm.SelectedBox!.Name);
        Assert.Equal(2, vm.SelectedBoxIndex);
        Assert.Contains(vm.PreviewModel.TextBoxes, b => TextOf(b) == "box 2");
    });

    [Fact]
    public void TPL_001_rename_box_refuses_a_name_taken_in_any_case() => Run("Plain", vm =>
    {
        vm.AddBox();
        h.EditorPrompts.Texts.Enqueue("BODY");
        vm.RenameBox();
        Assert.Equal("box 2", vm.SelectedBox!.Name);
        Assert.Contains("There is already a box called \"Body\".", h.EditorPrompts.Errors);
    });

    [Fact]
    public void TPL_027_renaming_a_box_slides_use_asks_with_the_count_first() => Run("Hymns", vm =>
    {
        h.EditorPrompts.Texts.Enqueue("verse");
        h.EditorPrompts.Confirms.Enqueue(false);
        vm.RenameBox();
        Assert.Equal("Body", vm.SelectedBox!.Name); // cancelled
        var question = Assert.Single(h.EditorPrompts.Confirmations);
        var use = h.Operations.BoxUse(vm.Template, "Body");
        Assert.True(use.Slides > 0);
        Assert.Contains($"{use.Slides} slides in {use.Shows} Shows use the box \"Body\"", question, StringComparison.Ordinal);

        h.EditorPrompts.Texts.Enqueue("verse");
        h.EditorPrompts.Confirms.Enqueue(true);
        vm.RenameBox();
        Assert.Equal("verse", vm.SelectedBox!.Name);
    });

    [Fact]
    public void TPL_027_removing_a_box_slides_use_asks_with_the_count_and_an_unused_box_goes_at_once() => Run("Hymns", vm =>
    {
        vm.AddBox();
        vm.RemoveBox(); // box 2: unused
        Assert.Empty(h.EditorPrompts.Confirmations);
        Assert.Equal(["Body", "Copyright"], vm.Boxes.Select(b => b.Name));

        vm.AddBox();
        vm.SelectedBoxIndex = 0;
        h.EditorPrompts.Confirms.Enqueue(false);
        vm.RemoveBox();
        Assert.Contains("use the box \"Body\"", Assert.Single(h.EditorPrompts.Confirmations), StringComparison.Ordinal);
        Assert.Equal(3, vm.Boxes.Count);
    });

    [Fact]
    public void TPL_001_removing_the_last_content_box_is_refused() => Run("Plain", vm =>
    {
        h.EditorPrompts.Confirms.Enqueue(true);
        vm.RemoveBox();
        Assert.Equal(["Body", "Copyright"], vm.Boxes.Select(b => b.Name));
        Assert.Contains(TemplateEditing.LastContentBoxReason, h.EditorPrompts.Errors);
    });

    [Fact]
    public void CCLI_004_the_copyright_box_tick_asks_with_the_count_when_slides_use_the_box() => Run("Hymns", vm =>
    {
        vm.AddBox(); // so "Body" isn't the last box for words
        vm.SelectedBoxIndex = 0;
        var before = vm.Template;
        var checkBox = new CheckBox { DataContext = vm };
        checkBox.SetBinding(ToggleButton.IsCheckedProperty, nameof(vm.IsCopyrightBox));

        h.EditorPrompts.Confirms.Enqueue(false);
        checkBox.IsChecked = true;

        var use = h.Operations.BoxUse(vm.Template, "Body");
        Assert.True(use.Slides > 0);
        Assert.Equal($"{use.Slides} slides in {use.Shows} Shows use the box \"Body\". Their words will show in the first box.",
            Assert.Single(h.EditorPrompts.Confirmations));
        Assert.Same(before, vm.Template);
        Assert.False(vm.IsCopyrightBox);
        Assert.False(checkBox.IsChecked); // it goes back

        h.EditorPrompts.Confirms.Enqueue(true);
        checkBox.IsChecked = true;
        Assert.Equal("Body", vm.Template.Boxes.Single(b => b.IsCopyrightBox).Name);

        checkBox.IsChecked = false; // clearing it never asks
        Assert.DoesNotContain(vm.Template.Boxes, b => b.IsCopyrightBox);
        Assert.Equal(2, h.EditorPrompts.Confirmations.Count);
    });

    [Fact]
    public void CCLI_004_the_last_box_for_words_is_refused_before_any_question() => Run("Hymns", vm =>
    {
        vm.IsCopyrightBox = true;

        Assert.Empty(h.EditorPrompts.Confirmations);
        Assert.Contains(TemplateEditing.LastContentBoxReason, h.EditorPrompts.Errors);
        Assert.False(vm.IsCopyrightBox);
    });

    [Fact]
    public void CCLI_004_ticking_copyright_box_on_another_box_moves_the_mark() => Run("Hymns", vm =>
    {
        vm.AddBox();
        vm.IsCopyrightBox = true;
        Assert.Equal([false, false, true], vm.Template.Boxes.Select(b => b.IsCopyrightBox));
        Assert.Equal("box 2", vm.Boxes.Single(b => b.IsCopyrightBox).Name);

        vm.IsCopyrightBox = false;
        Assert.DoesNotContain(vm.Template.Boxes, b => b.IsCopyrightBox);
        Assert.DoesNotContain(vm.PreviewModel.TextBoxes, b => b.IsCopyright);
    });

    [Fact]
    public void SLD_006_a_color_background_replaces_the_image() => Run("Hymns", vm =>
    {
        vm.SetBackgroundColor("#0B2545");
        Assert.Equal(new Background { Kind = MediaKind.SolidColor, ColorHex = "#0B2545", Fit = BackgroundFit.Fill }, vm.Template.Background);
        Assert.False(vm.BackgroundIsImage);
        Assert.Equal("Color #0B2545", vm.BackgroundDescription);
    });

    [Fact]
    public void LIB_003_choosing_an_image_copies_nothing_until_save_then_save_copies_it_into_the_library() => Run("Plain", vm =>
    {
        var source = h.ImageOutsideTheLibrary("rays.png");
        h.EditorPrompts.Images.Enqueue(source);
        vm.ChooseBackgroundImage();
        Assert.True(vm.BackgroundIsImage);
        Assert.Equal("Image rays.png", vm.BackgroundDescription);
        Assert.Equal(source, vm.PreviewImageFile);
        Assert.False(File.Exists(Path.Combine(h.Library.Layout.MediaFolder, "images", "rays.png")));

        vm.BackgroundFit = BackgroundFit.Fit;
        Assert.True(vm.Save());

        Assert.True(File.Exists(Path.Combine(h.Library.Layout.MediaFolder, "images", "rays.png")));
        var saved = h.Library.Templates.Load(vm.TemplateId)!.Result.Value!;
        Assert.Equal("media/images/rays.png", saved.Background.MediaPath?.Value);
        Assert.Equal((MediaKind.Image, BackgroundFit.Fit), (saved.Background.Kind, saved.Background.Fit));
        Assert.Null(vm.PreviewImageFile);
        Assert.False(vm.IsDirty);
    });

    [Fact]
    public void LIB_003_closing_with_discard_after_choosing_an_image_leaves_nothing_in_the_library() => Run("Plain", vm =>
    {
        h.EditorPrompts.Images.Enqueue(h.ImageOutsideTheLibrary("rays.png"));
        vm.ChooseBackgroundImage();
        h.EditorPrompts.Close.Enqueue(CloseChoice.Discard);
        Assert.True(vm.ConfirmClose());
        Assert.False(File.Exists(Path.Combine(h.Library.Layout.MediaFolder, "images", "rays.png")));
    });

    [Fact]
    public void SLD_021c_template_box_size_steps_and_undoes() => Run("Hymns", vm =>
    {
        vm.FontSize = 72;
        vm.StepFontSize(1);
        Assert.Equal(80, vm.FontSize, 6);
        vm.StepFontSize(-1);
        vm.StepFontSize(-1);
        Assert.Equal(64, vm.FontSize, 6);
        vm.Undo();
        Assert.Equal(72, vm.FontSize, 6);
    });

    [Fact]
    public void SAFE_003_undo_of_a_drag_restores_the_geometry_and_redo_brings_it_back() => Run("Hymns", vm =>
    {
        var before = vm.Template.Boxes[0].Geometry;
        vm.MoveBox(new RectRelative(0.1, 0.2, 0.5, 0.5));
        Assert.True(vm.CanUndo);

        vm.Undo();
        Assert.Equal(before, vm.Template.Boxes[0].Geometry);
        Assert.Equal(8, vm.X, 6);
        vm.Redo();
        Assert.Equal(new RectRelative(0.1, 0.2, 0.5, 0.5), vm.Template.Boxes[0].Geometry);
    });

    [Fact]
    public void SAFE_003_undo_brings_back_a_removed_box_and_its_selection_and_a_chosen_image() => Run("Plain", vm =>
    {
        vm.AddBox();
        vm.RemoveBox();
        vm.Undo();
        Assert.Equal("box 2", vm.SelectedBox!.Name);

        h.EditorPrompts.Images.Enqueue(h.ImageOutsideTheLibrary("a.png"));
        vm.ChooseBackgroundImage();
        h.EditorPrompts.Images.Enqueue(h.ImageOutsideTheLibrary("b.png"));
        vm.ChooseBackgroundImage();
        vm.Undo();
        Assert.EndsWith("a.png", vm.PreviewImageFile, StringComparison.Ordinal);
        vm.Undo();
        Assert.Null(vm.PreviewImageFile);
        Assert.False(vm.BackgroundIsImage);
    });

    [Fact]
    public void SAFE_001_edits_go_to_a_draft_not_the_file_until_save() => Run("Hymns", vm =>
    {
        var stamp = h.Library.Templates.Load(vm.TemplateId)!.Stamp;
        vm.Y = 20;
        h.Clock.Now += EditSession<Template>.AutosaveInterval;
        vm.Tick();
        Assert.Equal(stamp, h.Library.Templates.Load(vm.TemplateId)!.Stamp);
        Assert.NotNull(h.Drafts.Load(DraftKind.Template, vm.TemplateId.Value));
    });

    [Fact]
    public void TPL_003_save_puts_the_template_in_the_loaded_library_and_reports_it() => Run("Hymns", vm =>
    {
        vm.Y = 20;
        Assert.True(vm.Save());
        Assert.False(vm.IsDirty);
        Assert.Equal(0.2, h.Loaded.TemplateSet.Templates[vm.TemplateId].Boxes[0].Geometry.Y, 6);
        Assert.Contains(h.Changes, c => c.Templates && c.IsOwn);
    });

    [Fact]
    public void SAFE_001_closing_with_changes_asks_and_cancel_keeps_the_window() => Run("Hymns", vm =>
    {
        Assert.True(vm.ConfirmClose()); // no changes: no question
        Assert.Empty(h.EditorPrompts.Asked);

        vm.Y = 20;
        h.EditorPrompts.Close.Enqueue(CloseChoice.Cancel);
        Assert.False(vm.ConfirmClose());
        h.EditorPrompts.Close.Enqueue(CloseChoice.Save);
        Assert.True(vm.ConfirmClose());
        Assert.Equal(0.2, h.Library.Templates.Load(vm.TemplateId)!.Result.Value!.Boxes[0].Geometry.Y, 6);
    });

    [Fact]
    public void LIB_006_a_save_after_a_change_elsewhere_offers_save_as_copy() => Run("Hymns", vm =>
    {
        var file = h.Library.Templates.Load(vm.TemplateId)!;
        Assert.True(h.Library.Templates.Save(file.Result.Value! with { Name = "Hymns 2" }, file.Stamp).Succeeded);
        vm.Y = 20;
        h.EditorPrompts.Conflicts.Enqueue(ConflictChoice.SaveAsCopy);

        Assert.True(vm.Save());
        Assert.NotEqual(TemplatesHarness.IdNamed(h.Library, "Hymns 2"), vm.TemplateId);
        Assert.Equal("Hymns (copy)", vm.Template.Name);
        Assert.False(vm.IsDirty);
    });

    [Fact]
    public void LIB_007_a_template_changed_elsewhere_is_noted_not_loaded() => Run("Hymns", vm =>
    {
        vm.Y = 20;
        var file = h.Library.Templates.Load(vm.TemplateId)!;
        var changed = file.Result.Value! with { Background = new Background { Kind = MediaKind.SolidColor, ColorHex = "#FF0000" } };
        Assert.True(h.Library.Templates.Save(changed, file.Stamp).Succeeded);
        h.Loaded.Put(changed); // as the watcher's refresh would

        vm.OnLibraryChanged(new LibraryChanges(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), true, false, false));
        Assert.Single(vm.Notices);
        Assert.Equal(0.2, vm.Template.Boxes[0].Geometry.Y, 6);
        Assert.Equal(MediaKind.Image, vm.Template.Background.Kind);
    });

    [Fact]
    public void SLD_025_the_shadow_tick_gives_the_box_the_default_shadow_and_the_preview_draws_it() => Run("Hymns", vm =>
    {
        Assert.False(vm.Shadow);
        Assert.Null(vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Shadow);

        vm.Shadow = true;

        Assert.Equal(Shadow.Default, vm.Template.Boxes[0].Defaults.Shadow);
        Assert.Equal(Shadow.Default, vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Shadow);
        Assert.Equal("#000000", vm.ShadowColor);
        Assert.Null(vm.Template.Boxes[1].Defaults.Shadow); // per box

        vm.Undo();
        Assert.Null(vm.Template.Boxes[0].Defaults.Shadow);
    });

    [Fact]
    public void SLD_025_a_shadow_color_keeps_the_60_percent_opacity() => Run("Hymns", vm =>
    {
        vm.Shadow = true;

        vm.ShadowColor = "#1a3a6b";

        Assert.Equal(Shadow.Default with { ColorHex = "#991A3A6B" }, vm.Template.Boxes[0].Defaults.Shadow);
        Assert.Equal("#1A3A6B", vm.ShadowColor);
        vm.Shadow = false;
        Assert.Null(vm.Template.Boxes[0].Defaults.Shadow);
    });

    // ---- Outline (SLD-025a, C10.5 decision 6) ----

    [Fact]
    public void SLD_025a_the_outline_tick_gives_the_box_the_default_outline_and_the_preview_draws_it() => Run("Hymns", vm =>
    {
        Assert.False(vm.Outline);
        Assert.Null(vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Outline);

        vm.Outline = true;

        Assert.Equal(Outline.Default, vm.Template.Boxes[0].Defaults.Outline);
        Assert.Equal(new Outline("#000000", 0.002778), Outline.Default);
        Assert.Equal(Outline.Default, vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Outline);
        Assert.Equal("#000000", vm.OutlineColor);
        Assert.Equal(3, vm.OutlineWidth);
        Assert.Null(vm.Template.Boxes[1].Defaults.Outline); // per box

        vm.Undo();
        Assert.Null(vm.Template.Boxes[0].Defaults.Outline);
    });

    [Fact]
    public void SLD_025a_unticking_removes_the_outline_and_greys_color_and_width() => Run("Hymns", vm =>
    {
        vm.Outline = true;
        vm.OutlineColor = "#ffd54f";

        vm.Outline = false;

        Assert.False(vm.Outline); // the row's picker and Width bind IsEnabled to this
        Assert.Null(vm.Template.Boxes[0].Defaults.Outline);
        Assert.Null(vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Outline);
        vm.OutlineColor = "#FF0000"; // ignored while unticked
        vm.OutlineWidth = 6;
        Assert.Null(vm.Template.Boxes[0].Defaults.Outline);
    });

    [Fact]
    public void SLD_025a_outline_color_and_width_change_the_box_one_undo_step_each() => Run("Hymns", vm =>
    {
        vm.Outline = true;

        vm.OutlineColor = "#1a3a6b";
        vm.OutlineWidth = 5;

        Assert.Equal(new Outline("#1A3A6B", Math.Round(5.0 / 1080, 6)), vm.Template.Boxes[0].Defaults.Outline);
        Assert.Equal(vm.Template.Boxes[0].Defaults.Outline, vm.PreviewModel.TextBoxes.Single(b => !b.IsCopyright).Outline);
        vm.Undo();
        Assert.Equal(Outline.Default with { ColorHex = "#1A3A6B" }, vm.Template.Boxes[0].Defaults.Outline);
        vm.Undo();
        Assert.Equal(Outline.Default, vm.Template.Boxes[0].Defaults.Outline);
    });

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(8, 8)]
    [InlineData(20, 8)]
    public void SLD_025a_width_is_whole_pixels_from_1_to_8(int chosen, int expected) => Run("Hymns", vm =>
    {
        vm.Outline = true;

        vm.OutlineWidth = chosen;

        Assert.Equal(expected, vm.OutlineWidth);
        Assert.Equal(Math.Round(expected / 1080.0, 6), vm.Template.Boxes[0].Defaults.Outline!.Thickness);
    });

    [Fact]
    public void SLD_025a_a_hand_edited_width_shows_rounded()
    {
        var template = h.Named("Hymns");
        var box = template.Boxes[0];
        var edited = template with { Boxes = [box with { Defaults = box.Defaults with { Outline = new Outline("#FFFFFF", 4.4 / 1080) } }, .. template.Boxes.Skip(1)] };
        var stamp = h.Library.Templates.Load(template.Id)!.Stamp;
        Assert.True(h.Library.Templates.Save(edited, stamp).Succeeded);
        h.Loaded.Put(edited);

        Run("Hymns", vm =>
        {
            Assert.True(vm.Outline);
            Assert.Equal(4, vm.OutlineWidth);
            Assert.Equal("#FFFFFF", vm.OutlineColor);
        });
    }

    // ---- Picture Boxes (C3.1Mb, decision 10) ----

    private string WideImage() => TestImages.Png(Path.Combine(h.Library.Layout.Root, "..", "Pictures", "logo-wide.png"), 400, 200);

    private void AddWidePicture(TemplateEditorViewModel vm)
    {
        h.EditorPrompts.Pictures.Enqueue(WideImage());
        vm.AddPicture();
    }

    [Fact]
    public void SLD_031_add_picture_asks_for_a_picture_not_a_background_image() => Run("Hymns", vm =>
    {
        AddWidePicture(vm); // from the picture prompt: no background image is asked for

        Assert.Single(vm.Template.PictureBoxes);
        Assert.Empty(h.EditorPrompts.Pictures);
    });

    [Fact]
    public void SLD_033_add_picture_copies_at_once_and_adds_a_picture_row_after_the_text_boxes_selected() => Run("Hymns", vm =>
    {
        AddWidePicture(vm);

        var picture = Assert.Single(vm.Template.PictureBoxes);
        Assert.Equal("media/images/logo-wide.png", picture.MediaPath.Value);
        Assert.True(File.Exists(picture.MediaPath.ResolveUnder(h.Library.Layout.Root))); // before any Save
        Assert.Equal(PictureBoxEditing.NewGeometry(400, 200, Placement.Ratio(vm.Aspect)), picture.Geometry);
        Assert.Equal(BackgroundFit.Fit, picture.Fit);
        Assert.Equal(["Body", "Copyright  ©", "Picture: logo-wide.png"], vm.Boxes.Select(b => b.ToString()));
        Assert.Equal(2, vm.SelectedBoxIndex);
        Assert.True(vm.IsPictureSelected);
        Assert.Equal("Picture: logo-wide.png", vm.SelectedName);
        Assert.Equal(picture.Geometry, Assert.Single(vm.PreviewModel.Pictures).Geometry);
    });

    [Fact]
    public void SLD_033_position_and_fit_edit_the_selected_picture() => Run("Hymns", vm =>
    {
        var body = vm.Template.Boxes[0].Geometry;
        AddWidePicture(vm);

        vm.X = 10;
        vm.Width = 20;
        vm.PictureFit = BackgroundFit.Fill;

        var picture = vm.Template.PictureBoxes[0];
        Assert.Equal((0.1, 0.2, BackgroundFit.Fill), (picture.Geometry.X, picture.Geometry.Width, picture.Fit));
        Assert.Equal(10, vm.X, 6);
        Assert.Equal(body, vm.Template.Boxes[0].Geometry);

        vm.MoveBox(new RectRelative(0.95, 0.95, 0.2, 0.2)); // a drag, kept inside the canvas
        Assert.Equal(new RectRelative(0.8, 0.8, 0.2, 0.2), vm.Template.PictureBoxes[0].Geometry);

        vm.SelectedBoxIndex = 0;
        Assert.False(vm.IsPictureSelected);
        Assert.Equal(8, vm.X, 6);
    });

    [Fact]
    public void SLD_033_remove_takes_the_picture_away_without_asking() => Run("Hymns", vm =>
    {
        AddWidePicture(vm);

        vm.RemoveBox();

        Assert.Empty(vm.Template.PictureBoxes);
        Assert.Empty(h.EditorPrompts.Confirmations);
        Assert.Equal(["Body", "Copyright"], vm.Boxes.Select(b => b.Name));
        Assert.False(vm.IsPictureSelected);
        Assert.Equal(2, vm.Template.Boxes.Length);
    });

    [Fact]
    public void SLD_033_SAFE_003_undo_of_add_picture_restores_the_selection_and_redo_brings_the_picture_back() => Run("Hymns", vm =>
    {
        AddWidePicture(vm);
        vm.PictureFit = BackgroundFit.Stretch;

        vm.Undo();
        Assert.True(vm.IsPictureSelected);
        Assert.Equal(BackgroundFit.Fit, vm.PictureFit);
        vm.Undo();
        Assert.Empty(vm.Template.PictureBoxes);
        Assert.False(vm.IsPictureSelected);
        Assert.Equal(0, vm.SelectedBoxIndex);

        vm.Redo();
        Assert.True(vm.IsPictureSelected);
        Assert.Single(vm.Template.PictureBoxes);
    });

    [Fact]
    public void SLD_033_TPL_003_save_puts_the_picture_in_the_loaded_library_and_an_open_show_editor_shows_it() => Run("Hymns", vm =>
    {
        var session = ShowEditSession.Open(h.Library, h.Drafts, Storage.Samples.SampleLibrary.AmazingGraceId, h.Clock, null, out var problem)
            ?? throw new InvalidOperationException(problem);
        var show = new ShowEditorViewModel(session, h.Loaded, new Editing.FakePrompts());
        Assert.Empty(show.CanvasModel.Pictures);
        AddWidePicture(vm);

        Assert.True(vm.Save());
        show.OnLibraryChanged(LibraryChanges.OwnTemplates());

        Assert.Single(h.Loaded.TemplateSet.Templates[vm.TemplateId].PictureBoxes);
        Assert.Equal(vm.Template.PictureBoxes[0].Geometry, Assert.Single(show.CanvasModel.Pictures).Geometry);
        Assert.Empty(show.Pictures); // drawn, not selectable in the Show editor
    });
}
