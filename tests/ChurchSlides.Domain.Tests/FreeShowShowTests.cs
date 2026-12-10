using System.Text.Json.Nodes;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Tests;

/// <summary>
/// FreeShow shows converted for import (C10.8a; IMP-001, IMP-002, DEC-003, SHOW-008, SHOW-009, CAT-008). The files are
/// small made-up <c>.show</c> JSON, shaped as FreeShow writes them.
/// </summary>
public class FreeShowShowTests
{
    private static readonly Dictionary<string, string> Categories = new()
    {
        ["easyworship"] = "EasyWorship",
        ["scripture"] = "category.scripture",
        ["abc123"] = "Songs with Audio",
    };

    /// <summary>A slide: its group, global group, color, text lines and children.</summary>
    internal static JsonObject S(string? group = "", string? global = null, string? color = null, string[]? lines = null, string[]? children = null, JsonArray? items = null)
    {
        var slide = new JsonObject
        {
            ["group"] = group,
            ["color"] = color,
            ["settings"] = new JsonObject(),
            ["notes"] = "",
            ["items"] = items ?? new JsonArray(TextItem(lines ?? [])),
        };
        if (global is not null) slide["globalGroup"] = global;
        if (children is not null) slide["children"] = new JsonArray([.. children.Select(c => (JsonNode)c)]);
        return slide;
    }

    internal static JsonObject TextItem(params string[] lines) => new()
    {
        ["style"] = "top:88px;left:50px;",
        ["lines"] = new JsonArray([.. lines.Select(l => (JsonNode)Line(new JsonObject { ["style"] = "font-size:100px;", ["value"] = l }))]),
    };

    internal static JsonObject Line(params JsonObject[] runs) => new() { ["align"] = "", ["text"] = new JsonArray([.. runs]) };

    internal static JsonObject E(string id, bool disabled = false)
    {
        var entry = new JsonObject { ["id"] = id };
        if (disabled) entry["disabled"] = true;
        return entry;
    }

    /// <summary>A whole <c>.show</c> file: <c>[id, show]</c> with one active layout.</summary>
    internal static string File(
        Dictionary<string, JsonObject> slides,
        JsonObject[] order,
        string name = "Song",
        string? category = "easyworship",
        JsonObject? meta = null,
        JsonObject? extraLayouts = null,
        string activeLayout = "L1")
    {
        var layouts = new JsonObject { ["L1"] = new JsonObject { ["name"] = "Default", ["notes"] = "", ["slides"] = new JsonArray([.. order]) } };
        foreach (var (key, value) in extraLayouts ?? []) layouts[key] = value!.DeepClone();
        var slideMap = new JsonObject();
        foreach (var (id, slide) in slides) slideMap[id] = slide;
        var show = new JsonObject
        {
            ["name"] = name,
            ["category"] = category,
            ["settings"] = new JsonObject { ["activeLayout"] = activeLayout, ["template"] = "default" },
            ["meta"] = meta ?? new JsonObject { ["title"] = name, ["author"] = "", ["copyright"] = "", ["CCLI"] = "" },
            ["layouts"] = layouts,
            ["media"] = new JsonObject(),
            ["slides"] = slideMap,
        };
        return new JsonArray("show1", show).ToJsonString();
    }

    internal static FreeShowShow Parse(string json, bool keepEmphasis = false, FreeShowGroups? groups = null) =>
        FreeShowShow.Parse(json, groups ?? FreeShowGroups.Defaults, Categories, keepEmphasis);

    private static string Text(ImportedSlide slide) => slide.Content.ToPlainText();

    // ---- Playback order (DEC-003) --------------------------------------------------------

    [Fact]
    public void IMP_001_DEC_003_playback_order_follows_the_active_layout()
    {
        var other = new JsonObject { ["name"] = "Other", ["slides"] = new JsonArray(E("a")) };
        var show = Parse(File(
            new() { ["a"] = S("A", lines: ["one"]), ["b"] = S("B", lines: ["two"]), ["c"] = S("C", lines: ["three"]) },
            [E("c"), E("a")],
            extraLayouts: new JsonObject { ["L0"] = other }));

        Assert.Equal(["C", "A"], show.Slides.Select(s => s.Label));
        Assert.Equal(["three", "one"], show.Slides.Select(Text));
    }

    [Fact]
    public void IMP_001_DEC_003_the_first_layout_is_used_when_the_active_one_is_missing()
    {
        var show = Parse(File(new() { ["a"] = S("A"), ["b"] = S("B") }, [E("b")], activeLayout: "gone"));

        Assert.Equal(["B"], show.Slides.Select(s => s.Label));
    }

    [Fact]
    public void IMP_001_DEC_003_a_slide_used_twice_becomes_two_slides()
    {
        var show = Parse(File(
            new() { ["v"] = S("V", lines: ["verse"]), ["c"] = S("C", lines: ["chorus"]) },
            [E("v"), E("c"), E("c")]));

        Assert.Equal(["V", "C", "C"], show.Slides.Select(s => s.Label));
        Assert.Equal("chorus", Text(show.Slides[2]));
    }

    [Fact]
    public void IMP_001_children_follow_their_parent_and_take_its_title()
    {
        var show = Parse(File(
            new()
            {
                ["p"] = S("Verse 1", lines: ["first"], children: ["k1", "k2"]),
                ["k1"] = S(null, lines: ["second"]),
                ["k2"] = S(null, lines: ["third"]),
                ["c"] = S("Chorus", lines: ["chorus"]),
            },
            [E("p"), E("c")]));

        Assert.Equal(["Verse 1", "Verse 1", "Verse 1", "Chorus"], show.Slides.Select(s => s.Label));
        Assert.Equal(["first", "second", "third", "chorus"], show.Slides.Select(Text));
    }

    [Fact]
    public void IMP_001_SHOW_008_a_disabled_entry_is_skipped_by_default()
    {
        var show = Parse(File(
            new() { ["a"] = S("A", children: ["k"]), ["k"] = S(null), ["b"] = S("B") },
            [E("a", disabled: true), E("b")]));

        Assert.Equal([true, true, false], show.Slides.Select(s => s.SkippedByDefault));
    }

    [Fact]
    public void IMP_001_a_missing_slide_reference_is_left_out()
    {
        var show = Parse(File(new() { ["a"] = S("A", children: ["gone"]) }, [E("x"), E("a")]));

        Assert.Equal(["A"], show.Slides.Select(s => s.Label));
    }

    // ---- Titles and numbering ---------------------------------------------------------------

    [Fact]
    public void IMP_001_the_group_name_is_the_title()
    {
        var show = Parse(File(new() { ["a"] = S("  Opening Prayer ", global: "verse") }, [E("a")]));

        Assert.Equal("Opening Prayer", Assert.Single(show.Slides).Label);
    }

    [Theory]
    [InlineData("verse", "Verse")]
    [InlineData("pre_chorus", "Pre-Chorus")]
    [InlineData("break", "Break")]
    [InlineData("custom1", "Ending Hymn")]
    [InlineData("none", "")]
    [InlineData("unknown", "")]
    public void IMP_001_a_global_group_gives_its_name(string global, string label)
    {
        var groups = FreeShowGroups.Defaults.With("custom1", new FreeShowGroup("Ending Hymn", "#123456"));

        var show = Parse(File(new() { ["a"] = S("", global: global) }, [E("a")]), groups: groups);

        Assert.Equal(label, Assert.Single(show.Slides).Label);
    }

    [Fact]
    public void IMP_001_different_sections_with_one_group_are_numbered()
    {
        var show = Parse(File(
            new()
            {
                ["v1"] = S(global: "verse", lines: ["one"], children: ["k"]),
                ["k"] = S(null, lines: ["one more"]),
                ["c"] = S(global: "chorus", lines: ["chorus"]),
                ["v2"] = S(global: "verse", lines: ["two"]),
                ["v3"] = S("Verse", lines: ["three"]), // a typed name equal to a global group's counts as that group
            },
            [E("v1"), E("c"), E("v2"), E("c"), E("v3")]));

        Assert.Equal(["Verse 1", "Verse 1", "Chorus", "Verse 2", "Chorus", "Verse 3"], show.Slides.Select(s => s.Label));
    }

    [Fact]
    public void IMP_001_sections_with_the_same_text_share_a_number()
    {
        var show = Parse(File(
            new()
            {
                ["v1"] = S(global: "verse", lines: ["one"]),
                ["c1"] = S(global: "chorus", lines: ["same"]),
                ["v2"] = S(global: "verse", lines: ["two"]),
                ["c2"] = S(global: "chorus", lines: ["same"]),
                ["v3"] = S(global: "verse", lines: ["one"]),
            },
            [E("v1"), E("c1"), E("v2"), E("c2"), E("v3")]));

        Assert.Equal(["Verse 1", "Chorus", "Verse 2", "Chorus", "Verse 1"], show.Slides.Select(s => s.Label));
    }

    [Fact]
    public void IMP_001_typed_group_names_are_not_numbered()
    {
        var show = Parse(File(
            new() { ["a"] = S("Outline 3", lines: ["x"]), ["b"] = S("Outline 3", lines: ["y"]), ["c"] = S("Romans 16:17-20 #1", lines: ["z"]) },
            [E("a"), E("b"), E("c")]));

        Assert.Equal(["Outline 3", "Outline 3", "Romans 16:17-20 #1"], show.Slides.Select(s => s.Label));
    }

    // ---- Title colors (SHOW-009) ------------------------------------------------------------

    [Fact]
    public void IMP_001_SHOW_009_freeshow_default_colors_stay_automatic()
    {
        var show = Parse(File(
            new() { ["v"] = S(global: "verse", color: "#5825f5"), ["c"] = S(global: "chorus", color: "#F525D2"), ["x"] = S("Notes", color: null) },
            [E("v"), E("c"), E("x")]));

        Assert.All(show.Slides, s => Assert.Null(s.LabelColor));
    }

    [Fact]
    public void IMP_001_SHOW_009_a_settings_group_color_counts_as_freeshows_own()
    {
        var groups = FreeShowGroups.Defaults.With("verse", new FreeShowGroup("Verse", "#00ff00"));

        var show = Parse(File(new() { ["v"] = S(global: "verse", color: "#00ff00") }, [E("v")]), groups: groups);

        Assert.Null(Assert.Single(show.Slides).LabelColor);
    }

    [Fact]
    public void IMP_001_SHOW_009_a_chosen_color_maps_to_the_nearest_palette_color()
    {
        var show = Parse(File(
            new()
            {
                ["v"] = S(global: "verse", color: "#22aa44", children: ["k"]), // near Green
                ["k"] = S(null),
                ["n"] = S("Welcome", color: "#c02020"), // near Red; no global group
            },
            [E("v"), E("n")]));

        Assert.Equal(["green", "green", "red"], show.Slides.Select(s => s.LabelColor));
    }

    [Fact]
    public void IMP_001_SHOW_009_a_chosen_color_equal_to_the_automatic_one_is_not_saved()
    {
        var show = Parse(File(new() { ["c"] = S(global: "chorus", color: "#cc2222") }, [E("c")])); // nearest Red, Chorus is Red

        Assert.Null(Assert.Single(show.Slides).LabelColor);
    }

    // ---- Text and formatting ----------------------------------------------------------------

    [Fact]
    public void IMP_001_text_items_become_paragraphs_in_the_first_content_box()
    {
        var items = new JsonArray(TextItem("one", "", "two {x}"), TextItem("three"));

        var slide = Assert.Single(Parse(File(new() { ["a"] = S("A", items: items) }, [E("a")])).Slides);

        Assert.Equal(["one", "", "two {x}", "three"], slide.Content.Paragraphs.Select(p => new RichText { Paragraphs = [p] }.ToPlainText()));
    }

    [Fact]
    public void IMP_001_pictures_and_timers_are_dropped()
    {
        var items = new JsonArray(
            new JsonObject { ["type"] = "media", ["src"] = "C:/pictures/a.jpg" },
            new JsonObject { ["type"] = "timer", ["timerId"] = "t" },
            TextItem("words"));

        var slides = Parse(File(new() { ["a"] = S("A", items: items), ["b"] = S("B", items: [new JsonObject { ["type"] = "media" }]) }, [E("a"), E("b")])).Slides;

        Assert.Equal("words", Text(slides[0]));
        Assert.Empty(slides[1].Content.Paragraphs);
    }

    private static string StyledFile() => File(
        new()
        {
            ["a"] = S("A", items: [new JsonObject
            {
                ["lines"] = new JsonArray(Line(
                    new JsonObject { ["style"] = "font-family:Arial;font-weight: bold;color:#fff;", ["value"] = "Bold " },
                    new JsonObject { ["style"] = "font-style:italic;font-size:80px;text-decoration:underline;", ["value"] = "italic " },
                    new JsonObject { ["style"] = "font-weight:700;", ["value"] = "heavy " },
                    new JsonObject { ["style"] = "font-weight:400;font-style:normal;", ["value"] = "plain" })),
            }]),
        },
        [E("a")]);

    [Fact]
    public void IMP_002_formatting_is_stripped_by_default()
    {
        var content = Assert.Single(Parse(StyledFile()).Slides).Content;

        Assert.All(content.Paragraphs.SelectMany(p => p.Inlines), i => Assert.Null(i.Format));
        Assert.Equal("Bold italic heavy plain", content.ToPlainText());
    }

    [Fact]
    public void IMP_002_keep_bold_and_italic_keeps_only_those()
    {
        var runs = Assert.Single(Assert.Single(Parse(StyledFile(), keepEmphasis: true).Slides).Content.Paragraphs).Inlines.Cast<TextRun>().ToList();

        Assert.Equal(["Bold ", "italic ", "heavy ", "plain"], runs.Select(r => r.Text));
        Assert.Equal(new RunFormat { Bold = true }, runs[0].Format);
        Assert.Equal(new RunFormat { Italic = true }, runs[1].Format);
        Assert.Equal(new RunFormat { Bold = true }, runs[2].Format);
        Assert.Null(runs[3].Format);
    }

    // ---- Show fields ------------------------------------------------------------------------

    [Theory]
    [InlineData("© 1990 Some Music", "1990 Some Music", false)]
    [InlineData("Copyright © 2001 Them", "2001 Them", false)]
    [InlineData("public domain", null, true)]
    public void IMP_001_metadata_from_meta(string copyright, string? text, bool publicDomain)
    {
        var meta = new JsonObject { ["title"] = "x", ["author"] = " Ann Writer, Bob Writer ", ["copyright"] = copyright, ["CCLI"] = "12345" };

        var metadata = Parse(File(new() { ["a"] = S("A") }, [E("a")], meta: meta)).Metadata!;

        Assert.Equal("Ann Writer, Bob Writer", metadata.Authors);
        Assert.Equal("12345", metadata.CcliSongNumber);
        Assert.Equal(text, metadata.Copyright);
        Assert.Equal(publicDomain, metadata.IsPublicDomain);
    }

    [Fact]
    public void IMP_001_a_numeric_ccli_number_is_read()
    {
        var meta = new JsonObject { ["CCLI"] = 7654321 };

        Assert.Equal("7654321", Parse(File(new() { ["a"] = S("A") }, [E("a")], meta: meta)).Metadata!.CcliSongNumber);
    }

    [Fact]
    public void IMP_001_empty_meta_gives_no_metadata()
    {
        var meta = new JsonObject { ["title"] = "Song", ["author"] = " ", ["copyright"] = "", ["CCLI"] = "", ["key"] = "" };

        Assert.Null(Parse(File(new() { ["a"] = S("A") }, [E("a")], meta: meta)).Metadata);
    }

    [Fact]
    public void IMP_001_title_is_the_trimmed_name()
    {
        var meta = new JsonObject { ["title"] = "The Bible's copyright" };

        Assert.Equal("Above All {AUDIO}", Parse(File(new() { ["a"] = S("A") }, [E("a")], name: " Above All {AUDIO} ", meta: meta)).Title);
    }

    [Theory]
    [InlineData("abc123", "Songs with Audio")]
    [InlineData("scripture", "Scripture")]
    [InlineData(null, null)]
    [InlineData("gone", null)]
    public void IMP_001_CAT_008_the_freeshow_category_name_is_a_tag(string? category, string? name)
    {
        Assert.Equal(name, Parse(File(new() { ["a"] = S("A") }, [E("a")], category: category)).CategoryName);
    }

    [Fact]
    public void IMP_001_a_show_with_no_layouts_has_no_slides()
    {
        var json = File(new() { ["a"] = S("A") }, []);

        Assert.Empty(Parse(json).Slides);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[\"id\"]")]
    [InlineData("[\"id\", {\"name\": \"x\", \"slides\": []}]")]
    [InlineData("[\"id\", {\"slides\": {}}]")]
    public void IMP_001_an_unreadable_file_throws_format_exception(string json)
    {
        Assert.Throws<FormatException>(() => Parse(json));
    }
}
