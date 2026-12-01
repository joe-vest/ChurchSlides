using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Library Variable list, the Service Variables form and line breaks (C3.2a: VAR-007..010, SLD-021b).</summary>
public class VariablesTests
{
    private static TokenRun Var(string name, RunFormat? format = null) => Tok(new VariableToken { Name = name }, format);

    private static Show ShowWith(int n, params Inline[][] boxes) => ShowOf(
        [SlideOf(1, [.. boxes.Select((inlines, i) => Box(Rich(inlines), id: i + 1))])]) with
    { Id = I<Show>(n), Title = $"Show {n}" };

    private static ShowReferenceItem Ref(int item, int show) => new() { Id = I<ServiceItem>(item), ShowId = I<Show>(show) };

    private static LibrarySettings ListOf(params VariableDefinition[] definitions) => new() { Variables = [.. definitions] };

    private static VariableDefinition Def(string name, VariableKind kind = VariableKind.Text, params string[] choices) =>
        new() { Name = name, Kind = kind, Choices = [.. choices] };

    // ---- Files (decisions 1 and 2) ----

    [Fact]
    public void SLD_021b_a_line_break_round_trips_as_a_newline_in_the_runs_text()
    {
        var show = ShowOf([SlideOf(1, Box(Rich(Run("first line\nsecond line"))))]);
        var json = VersionedFile.Serialize(show);

        var loaded = VersionedFile.Deserialize<Show>(json);

        Assert.Contains("\"text\": \"first line\\nsecond line\"", json);
        Assert.Equal("first line\nsecond line", ((TextRun)loaded.Value!.Slides[0].TextBoxes[0].Content.Paragraphs[0].Inlines[0]).Text);
        Assert.Equal(json, VersionedFile.Serialize(loaded.Value!));
    }

    [Fact]
    public void SLD_021b_normalize_keeps_a_line_break_inside_a_paragraph()
    {
        var text = new RichText { Paragraphs = [new Paragraph { Inlines = [Run("a\n"), Run("b")], List = ListKind.Bullet, Indent = 1 }] };

        var normalized = RichTextEdit.Normalize(text);

        Assert.Single(normalized.Paragraphs);
        Assert.Equal("a\nb", Assert.IsType<TextRun>(Assert.Single(normalized.Paragraphs[0].Inlines)).Text);
        Assert.Equal(3, RichTextEdit.Length(normalized));
    }

    [Fact]
    public void VAR_009_the_library_variable_list_round_trips()
    {
        var settings = ListOf(Def("preacher", VariableKind.Text, "Pastor Sam", "Pastor Lee"), Def("catechismAnswer", VariableKind.LongText));
        var json = VersionedFile.Serialize(settings);

        var loaded = VersionedFile.Deserialize<LibrarySettings>(json).Value!;

        Assert.Equal(["preacher", "catechismAnswer"], loaded.Variables.Select(d => d.Name));
        Assert.Equal([VariableKind.Text, VariableKind.LongText], loaded.Variables.Select(d => d.Kind));
        Assert.Equal(["Pastor Sam", "Pastor Lee"], loaded.Variables[0].Choices.ToArray());
        Assert.Empty(loaded.Variables[1].Choices.ToArray());
        Assert.Contains("\"kind\": \"LongText\"", json);
        Assert.Equal(json, VersionedFile.Serialize(loaded));
    }

    [Fact]
    public void VAR_009_library_settings_without_a_list_are_written_as_before_and_read_with_an_empty_list()
    {
        var json = VersionedFile.Serialize(new LibrarySettings());

        Assert.DoesNotContain("variables", json, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(VersionedFile.Deserialize<LibrarySettings>(json).Value!.Variables);
        Assert.DoesNotContain("choices", VersionedFile.Serialize(ListOf(Def("x", VariableKind.LongText))));
    }

    // ---- The Service form (decisions 4 and 7) ----

    [Fact]
    public void VAR_007_rows_list_every_variable_used_by_any_slide_in_service_order()
    {
        var welcome = ShowWith(1, [Var("preacher")], [Var("sermonTitle")]);
        var sermon = ShowWith(2, [Var("sermonTitle"), Run(" by "), Var("preacher")]);
        var copy = new ShowCopyItem { Id = I<ServiceItem>(13), LocalShow = ShowWith(3, [Var("reader")]) };
        var service = ServiceWith() with { Items = [Ref(11, 1), Ref(12, 2), copy, new PlaceholderItem { Id = I<ServiceItem>(14), Placeholder = new() { Label = "Song" } }] };

        var rows = ServiceVariables.Rows(service, id => id == I<Show>(1) ? welcome : id == I<Show>(2) ? sermon : null, new LibrarySettings());

        Assert.Equal(["preacher", "sermonTitle", "reader"], rows.Select(r => r.Name));
        Assert.Equal([I<ServiceItem>(11), I<ServiceItem>(12)], rows[0].UsedIn.ToArray());
        Assert.Equal([I<ServiceItem>(13)], rows[2].UsedIn.ToArray());
        Assert.All(rows, r => Assert.Null(r.Value));
        Assert.All(rows, r => Assert.False(r.IsFilled));
    }

    [Fact]
    public void VAR_007_defined_but_unused_variables_come_after_the_used_ones()
    {
        var service = ServiceWith([new Variable { Name = "oldNote", Value = "bring chairs" }, new Variable { Name = "preacher", Value = "Sam" }])
            with
        { Items = [Ref(11, 1)] };

        var rows = ServiceVariables.Rows(service, _ => ShowWith(1, [Var("preacher")]), new LibrarySettings());

        Assert.Equal(["preacher", "oldNote"], rows.Select(r => r.Name));
        Assert.True(rows[0].IsUsed);
        Assert.Equal("Sam", rows[0].Value);
        Assert.False(rows[1].IsUsed);
        Assert.Equal("bring chairs", rows[1].Value);
    }

    [Fact]
    public void VAR_001_rows_match_names_ignoring_case_and_show_the_library_spelling()
    {
        var shows = new Dictionary<Id<Show>, Show> { [I<Show>(1)] = ShowWith(1, [Var("PREACHER")]), [I<Show>(2)] = ShowWith(2, [Var("preacher"), Var("Reader")]) };
        var service = ServiceWith([new Variable { Name = "reader", Value = "Jo" }]) with { Items = [Ref(11, 1), Ref(12, 2)] };

        var rows = ServiceVariables.Rows(service, id => shows.GetValueOrDefault(id), ListOf(Def("Preacher")));

        Assert.Equal(["Preacher", "reader"], rows.Select(r => r.Name)); // the list's spelling, else the Service's
        Assert.Equal([I<ServiceItem>(11), I<ServiceItem>(12)], rows[0].UsedIn.ToArray());
        Assert.Equal("Jo", rows[1].Value);
    }

    [Fact]
    public void VAR_007_a_name_used_first_on_a_slide_keeps_that_spelling_when_nothing_else_names_it()
    {
        var service = ServiceWith() with { Items = [Ref(11, 1)] };

        var rows = ServiceVariables.Rows(service, _ => ShowWith(1, [Var("sermonTitle")], [Var("SERMONTITLE")]), new LibrarySettings());

        Assert.Equal("sermonTitle", Assert.Single(rows).Name);
    }

    [Fact]
    public void VAR_009_rows_take_kind_and_choices_from_the_library_list()
    {
        var service = ServiceWith() with { Items = [Ref(11, 1)] };
        var settings = ListOf(Def("preacher", VariableKind.Text, "Pastor Sam", "Pastor Lee"), Def("answer", VariableKind.LongText), Def("unused"));

        var rows = ServiceVariables.Rows(service, _ => ShowWith(1, [Var("preacher")], [Var("answer")]), settings);

        Assert.Equal(["preacher", "answer"], rows.Select(r => r.Name)); // a Library name no slide uses isn't listed
        Assert.Equal(VariableKind.Text, rows[0].Kind);
        Assert.Equal(["Pastor Sam", "Pastor Lee"], rows[0].Choices.ToArray());
        Assert.Equal(VariableKind.LongText, rows[1].Kind);
    }

    [Fact]
    public void VAR_009_a_name_not_on_the_list_is_text()
    {
        var service = ServiceWith() with { Items = [Ref(11, 1)] };

        var row = Assert.Single(ServiceVariables.Rows(service, _ => ShowWith(1, [Var("guest")]), ListOf(Def("answer", VariableKind.LongText))));

        Assert.Equal(VariableKind.Text, row.Kind);
        Assert.Empty(row.Choices.ToArray());
    }

    [Fact]
    public void VAR_007_setting_a_value_defines_an_undefined_variable()
    {
        var service = ServiceWith();

        var changed = ServiceVariables.SetValue(service, "preacher", "Pastor Sam");

        var variable = Assert.Single(changed.Variables);
        Assert.Equal(("preacher", "Pastor Sam"), (variable.Name, variable.Value));
    }

    [Fact]
    public void VAR_007_setting_a_value_changes_the_existing_variable_ignoring_case_and_keeps_its_spelling()
    {
        var service = ServiceWith([new Variable { Name = "Preacher", Value = "Sam" }]);

        var changed = ServiceVariables.SetValue(service, "preacher", "Lee");

        Assert.Equal(("Preacher", "Lee"), (changed.Variables[0].Name, changed.Variables[0].Value));
    }

    [Fact]
    public void VAR_007_clearing_a_value_keeps_the_variable_with_an_empty_value()
    {
        var service = ServiceWith([new Variable { Name = "preacher", Value = "Sam" }]);

        var changed = ServiceVariables.SetValue(service, "preacher", "");

        Assert.Equal("", Assert.Single(changed.Variables).Value);
    }

    [Fact]
    public void VAR_007_an_empty_value_on_an_undefined_row_or_an_unchanged_value_changes_nothing()
    {
        var service = ServiceWith([new Variable { Name = "preacher", Value = "Sam" }]);

        Assert.Same(service, ServiceVariables.SetValue(service, "reader", ""));
        Assert.Same(service, ServiceVariables.SetValue(service, "PREACHER", "Sam"));
    }

    [Fact]
    public void VAR_010_a_value_keeps_its_line_breaks_stored_as_newlines()
    {
        var changed = ServiceVariables.SetValue(ServiceWith(), "answer", "That I\r\nam not my own");

        Assert.Equal("That I\nam not my own", changed.Variables[0].Value);
    }

    [Fact]
    public void VAR_007_remove_only_removes_unused_variables()
    {
        var service = ServiceWith([new Variable { Name = "preacher", Value = "Sam" }, new Variable { Name = "oldNote", Value = "x" }])
            with
        { Items = [Ref(11, 1)] };
        Show? Find(Id<Show> _) => ShowWith(1, [Var("Preacher")]);

        Assert.Same(service, ServiceVariables.Remove(service, "preacher", Find));
        Assert.Same(service, ServiceVariables.Remove(service, "nothing", Find));
        Assert.Equal(["preacher"], ServiceVariables.Remove(service, "OLDNOTE", Find).Variables.Select(v => v.Name));
    }

    [Fact]
    public void VAR_002_insert_names_are_the_library_list_and_names_used_on_slides_alphabetical_one_per_name()
    {
        var shows = new[] { ShowWith(1, [Var("sermonTitle"), Var("PREACHER")]) };
        var services = new[] { ServiceWith() with { Items = [new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = ShowWith(2, [Var("reader")]) }] } };

        var names = ServiceVariables.InsertNames(ListOf(Def("preacher"), Def("answer", VariableKind.LongText)), shows, services);

        Assert.Equal(["answer", "preacher", "reader", "sermonTitle"], names.ToArray());
    }

    // ---- The Library list (decision 3) ----

    [Fact]
    public void VAR_009_add_puts_a_text_name_on_the_list()
    {
        var result = VariableListEditing.Add(new LibrarySettings(), " preacher ");

        Assert.True(result.Succeeded);
        var definition = Assert.Single(result.Settings.Variables);
        Assert.Equal(("preacher", VariableKind.Text), (definition.Name, definition.Kind));
        Assert.Empty(definition.Choices.ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("sermon title")]
    [InlineData("{{x}}")]
    public void VAR_009_add_refuses_a_name_that_breaks_the_name_rule(string name)
    {
        var settings = new LibrarySettings();

        var result = VariableListEditing.Add(settings, name);

        Assert.Equal(VariableListEditing.BadNameReason, result.RefusedReason);
        Assert.Same(settings, result.Settings);
    }

    [Fact]
    public void VAR_009_add_refuses_a_name_already_on_the_list_ignoring_case()
    {
        var result = VariableListEditing.Add(ListOf(Def("Preacher")), "preacher");

        Assert.Equal(VariableListEditing.DuplicateReason("Preacher"), result.RefusedReason);
    }

    [Fact]
    public void VAR_009_remove_drops_the_name_ignoring_case()
    {
        var settings = VariableListEditing.Remove(ListOf(Def("preacher"), Def("reader")), "PREACHER");

        Assert.Equal(["reader"], settings.Variables.Select(d => d.Name));
    }

    [Fact]
    public void VAR_009_choices_are_trimmed_without_blanks_or_repeats()
    {
        var settings = VariableListEditing.SetChoices(ListOf(Def("preacher")), "preacher", [" Pastor Sam ", "", "  ", "Pastor Lee", "pastor sam"]);

        Assert.Equal(["Pastor Sam", "Pastor Lee"], settings.Variables[0].Choices.ToArray());
    }

    [Fact]
    public void VAR_009_long_text_has_no_choices()
    {
        var withChoices = ListOf(Def("answer", VariableKind.Text, "a", "b"));

        var longText = VariableListEditing.SetKind(withChoices, "answer", VariableKind.LongText);

        Assert.Equal(VariableKind.LongText, longText.Variables[0].Kind);
        Assert.Empty(longText.Variables[0].Choices.ToArray());
        Assert.Empty(VariableListEditing.SetChoices(longText, "answer", ["c"]).Variables[0].Choices.ToArray());
    }

    // ---- Resolution (VAR-008, VAR-010) ----

    [Fact]
    public void VAR_008_the_library_list_never_gives_a_value()
    {
        var show = ShowOf([SlideOf(1, Box(Rich(Var("preacher"))))]);
        var library = ListOf(Def("preacher", VariableKind.Text, "Pastor Sam"));

        var model = SlideResolver.Resolve(show.Slides[0], Ctx(show, Set([Tpl(1)], I<Template>(1)), ServiceWith(), library));

        Assert.Equal("", TextOf(model.TextBoxes[0]));
        Assert.Contains(new VariableUndefined("preacher"), model.Problems);
    }

    [Fact]
    public void VAR_010_a_multi_line_value_resolves_to_one_run_with_its_line_breaks_and_the_tokens_formatting()
    {
        var bold = new RunFormat { Bold = true };
        var show = ShowOf([SlideOf(1, Box(Rich(Run("A. "), Var("answer", bold))))]);
        var service = ServiceWith([new Variable { Name = "answer", Value = "That I\nam not my own" }]);

        var model = SlideResolver.Resolve(show.Slides[0], Ctx(show, Set([Tpl(1)], I<Template>(1)), service));

        var paragraph = Assert.Single(model.TextBoxes[0].Paragraphs);
        var value = Assert.IsType<RenderTextRun>(paragraph.Runs[1]);
        Assert.Equal("That I\nam not my own", value.Text);
        Assert.True(value.Style.Bold);
    }
}
