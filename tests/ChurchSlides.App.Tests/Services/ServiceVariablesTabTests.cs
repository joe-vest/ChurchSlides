using System.Windows.Media;
using ChurchSlides.App.Services;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Services;

/// <summary>
/// The Service editor's Variables tab (C3.2b decisions 4-9) on the sample Service: the Welcome item uses
/// <c>{{sermonTitle}}</c> and <c>{{preacher}}</c> (Text, choices "Pastor Sam" and "Pastor Lee"), the Catechism item
/// <c>{{catechismQuestion}}</c> and <c>{{catechismAnswer}}</c> (Long text). All four are filled.
/// </summary>
public sealed class ServiceVariablesTabTests : IDisposable
{
    private readonly ServicesHarness h = new();

    public void Dispose() => h.Dispose();

    private static ServiceVariableRow Row(ServiceEditorViewModel vm, string name) => vm.Variables.Single(r => r.Name == name);

    private static string? ValueOf(ServiceEditorViewModel vm, string name) => vm.Service.Variables.SingleOrDefault(v => v.Name == name)?.Value;

    private static string TextOf(RenderModel model) =>
        string.Concat(model.TextBoxes.SelectMany(b => b.Paragraphs).SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));

    [Fact]
    public void VAR_007_the_variables_tab_lists_the_services_variables_with_not_filled_count()
    {
        var vm = h.Edit();

        Assert.Equal(["sermonTitle", "preacher", "catechismQuestion", "catechismAnswer"], vm.Variables.Select(r => r.Name));
        Assert.Equal("Welcome", Row(vm, "preacher").UsedIn);
        Assert.Equal("Catechism", Row(vm, "catechismAnswer").UsedIn);
        Assert.All(vm.Variables, r => Assert.True(r.IsUsed));
        Assert.Equal(0, vm.UnfilledCount);
        Assert.Equal("Variables", vm.VariablesHeader);
        Assert.Equal(0, vm.FirstUnfilledIndex);

        Row(vm, "preacher").Value = "";

        Assert.Equal("", ValueOf(vm, "preacher")); // cleared, still defined (decision 7)
        Assert.True(Row(vm, "preacher").IsNotFilled);
        Assert.Equal(1, vm.UnfilledCount);
        Assert.Equal("Variables (1 not filled)", vm.VariablesHeader);
        Assert.Equal(1, vm.FirstUnfilledIndex);
    }

    [Fact]
    public void VAR_009_a_variable_with_choices_offers_them_and_takes_free_text()
    {
        var vm = h.Edit();
        var preacher = Row(vm, "preacher");

        Assert.True(preacher.HasChoices);
        Assert.Equal(["Pastor Sam", "Pastor Lee"], preacher.Choices);
        Assert.True(Row(vm, "sermonTitle").IsOneLine); // not on the Library list: Text

        preacher.Value = "Guest Speaker";

        Assert.Equal("Guest Speaker", ValueOf(vm, "preacher"));
        Assert.Same(preacher, Row(vm, "preacher")); // the same row, so the focus stays where Tab put it
    }

    [Fact]
    public void VAR_010_a_long_text_value_keeps_its_line_breaks_and_a_one_line_value_its_first_line()
    {
        var vm = h.Edit();
        Assert.True(Row(vm, "catechismAnswer").IsLongText);

        Row(vm, "catechismAnswer").Value = "First line\r\nsecond line";
        Row(vm, "sermonTitle").Value = "Pasted title\r\nand more";

        Assert.Equal("First line\nsecond line", ValueOf(vm, "catechismAnswer"));
        Assert.Equal("Pasted title", ValueOf(vm, "sermonTitle"));
    }

    [Fact]
    public void VAR_007_SAFE_003_a_value_change_is_one_undo_step_and_marks_the_service_dirty()
    {
        var vm = h.Edit();

        Row(vm, "sermonTitle").Value = "Hope";
        Row(vm, "sermonTitle").Value = "Hope"; // leaving the box again changes nothing

        Assert.True(vm.IsDirty);
        Assert.EndsWith("●", vm.Title, StringComparison.Ordinal);
        vm.Undo();
        Assert.Equal("Light for the Path", Row(vm, "sermonTitle").Value);
        Assert.False(vm.CanUndo);
        vm.Redo();
        Assert.Equal("Hope", Row(vm, "sermonTitle").Value);
        Assert.True(vm.Save());
        Assert.Equal("Hope", h.OnDisk(SampleLibrary.ServiceId).Variables.Single(v => v.Name == "sermonTitle").Value);
    }

    [Fact]
    public void VAR_007_an_unused_variable_comes_after_a_divider_and_only_it_can_be_removed()
    {
        var vm = h.Edit();

        vm.SetVariable("oldNote", "bring chairs");

        var old = Row(vm, "oldNote");
        Assert.Equal(4, vm.Variables.ToList().IndexOf(old));
        Assert.True(old.IsFirstUnused);
        Assert.True(old.CanRemove);
        Assert.False(Row(vm, "preacher").CanRemove);

        vm.RemoveVariable("preacher");
        Assert.Equal("Pastor Sam", ValueOf(vm, "preacher"));
        vm.RemoveVariable("oldNote");
        Assert.DoesNotContain(vm.Variables, r => r.Name == "oldNote");
        vm.Undo();
        Assert.Equal("bring chairs", Row(vm, "oldNote").Value);
    }

    [Fact]
    public void SLD_028_a_value_too_long_for_its_box_is_marked()
    {
        var vm = h.Edit();
        var answer = Row(vm, "catechismAnswer");
        Assert.False(answer.IsTooLong);

        answer.Value = string.Join("\n", Enumerable.Range(1, 30).Select(n => $"Line {n} of a very long answer"));

        Assert.True(answer.IsTooLong);
        Assert.False(Row(vm, "catechismQuestion").IsTooLong);
        answer.Value = "Short";
        Assert.False(answer.IsTooLong);
    }

    [Fact]
    public void VAR_002_a_value_change_redraws_the_selected_items_thumbnails_and_long_text_rows_show_one()
    {
        var drawn = new List<RenderModel>();
        var vm = h.Edit(thumbnails: model =>
        {
            drawn.Add(model);
            return Task.FromResult<ImageSource?>(null);
        });
        Assert.Contains(drawn, m => TextOf(m).Contains("That I with body and soul", StringComparison.Ordinal)); // the catechism row's thumbnail
        vm.ItemIndex = 0; // Welcome
        drawn.Clear();

        Row(vm, "preacher").Value = "Pastor Lee";

        Assert.Contains(drawn, m => TextOf(m).Contains("with Pastor Lee", StringComparison.Ordinal));
    }
}
