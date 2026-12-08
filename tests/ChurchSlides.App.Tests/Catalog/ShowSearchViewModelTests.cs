using System.Globalization;
using ChurchSlides.App.Catalog;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>The reusable search box, filters and list (C2.4b; CAT-001, CAT-003..006).</summary>
public sealed class ShowSearchViewModelTests : IDisposable
{
    private readonly CatalogHarness h = new();

    private ShowSearchViewModel Search => h.ViewModel.Search;

    public void Dispose() => h.Dispose();

    private string[] Titles() => [.. Search.Results.Select(r => r.Title)];

    [Fact]
    public void CAT_003_an_empty_search_lists_every_show_by_title_with_kind_and_category()
    {
        Assert.Equal(["Amazing Grace", "Benediction", "Catechism", "Communion liturgy A", "Communion liturgy B", "Doxology", "Morning Light", "River of Grace", "Sermon outline", "Service countdown", "Welcome"], Titles());
        var grace = Search.Results[0];
        Assert.Equal("Song", grace.Kind);
        Assert.Equal("Hymns", grace.Category);
        Assert.Null(grace.MatchNote);
        Assert.Equal("Presentation", Search.Results[1].Kind);
    }

    [Fact]
    public void CAT_003_each_keystroke_updates_the_results_and_selects_the_first()
    {
        Search.Text = "g";
        Assert.Contains("Amazing Grace", Titles());
        Search.Text = "gr";
        Assert.Equal("Amazing Grace", Search.Selected?.Title);
        Search.Text = "grx";
        Assert.Empty(Search.Results);
        Assert.Null(Search.Selected);
    }

    [Fact]
    public void CAT_004_a_lyric_match_says_in_lyrics_and_comes_after_title_matches()
    {
        Search.Text = "grace";

        Assert.Equal(["Amazing Grace", "River of Grace"], Titles()[..2]);
        Assert.All(Search.Results.Take(2), r => Assert.Null(r.MatchNote));
        Assert.DoesNotContain("Morning Light", Titles());

        Search.Text = "valley wakes";
        var hit = Assert.Single(Search.Results);
        Assert.Equal("Morning Light", hit.Title);
        Assert.Equal(ShowSearchViewModel.InLyrics, hit.MatchNote);
    }

    [Fact]
    public void CAT_004_a_ccli_number_match_says_so()
    {
        Search.Text = "7654321";

        var hit = Assert.Single(Search.Results);
        Assert.Equal(ShowSearchViewModel.CcliNumber, hit.MatchNote);
    }

    [Fact]
    public void CAT_001_kind_and_category_filters_narrow_the_list()
    {
        Assert.Equal(["All", "Songs", "Presentations"], Search.Kinds.Select(k => k.Label));
        Assert.Equal(["All", "Communion liturgy", "Hymns", "Scripture", "Welcome", "Worship"], Search.Categories.Select(c => c.Label));

        Search.Kind = Search.Kinds[2];
        Assert.Equal(["Benediction", "Catechism", "Communion liturgy A", "Communion liturgy B", "Sermon outline", "Service countdown", "Welcome"], Titles());

        Search.Kind = Search.Kinds[0];
        Search.Category = Search.Categories.Single(c => c.Label == "Hymns");
        Assert.Equal(["Amazing Grace", "Doxology"], Titles());

        Search.Kind = Search.Kinds[2];
        Assert.Empty(Search.Results);
    }

    [Fact]
    public void Decision_10_a_show_whose_category_is_missing_says_no_category_and_appears_under_all_only()
    {
        var orphan = h.ShowTitled("Doxology") with { CategoryId = new Id<Category>(Guid.NewGuid()) };
        h.Loaded.Put(orphan);
        h.Search.Upsert(orphan);
        h.ViewModel.OnLibraryChanged();

        Assert.Equal(ShowSearchViewModel.NoCategory, Search.Results.Single(r => r.Title == "Doxology").Category);
        foreach (var category in Search.Categories.Skip(1))
        {
            Search.Category = category;
            Assert.DoesNotContain("Doxology", Titles());
        }
    }

    [Fact]
    public void CAT_005_a_library_change_refreshes_the_list_and_keeps_the_selection()
    {
        Search.Selected = Search.Results.Single(r => r.ShowId == SampleLibrary.AmazingGraceId);

        Assert.IsType<CatalogResult.Done>(h.Operations.Rename(h.ShowTitled("Doxology").Id, "Zion Doxology"));

        Assert.Equal("Zion Doxology", Titles()[^1]);
        Assert.Equal(SampleLibrary.AmazingGraceId, Search.Selected?.ShowId);
    }

    [Fact]
    public void CAT_005_a_deleted_category_leaves_the_filter_on_all()
    {
        var welcome = h.CategoryNamed("Welcome");
        Search.Category = Search.Categories.Single(c => c.Id == welcome);

        Assert.IsType<CatalogResult.Done>(h.Operations.DeleteCategory(welcome, h.CategoryNamed("Hymns")));

        Assert.Null(Search.Category.Id);
        Assert.DoesNotContain(Search.Categories, c => c.Id == welcome);
        Assert.Equal(11, Search.Results.Count);
    }

    [Fact]
    public void CAT_006_filters_can_be_preset_and_locked_for_other_screens()
    {
        var worship = h.CategoryNamed("Worship");
        Search.Lock(ShowKind.Song, worship);

        Assert.False(Search.CanChangeFilters);
        Assert.Equal(["Morning Light", "River of Grace"], Titles());
        Search.Kind = Search.Kinds[0];
        Search.Category = Search.Categories[0];
        Assert.Equal(["Morning Light", "River of Grace"], Titles());
    }

    [Fact]
    public void CAT_003_arrow_keys_move_the_selection_within_the_list()
    {
        Search.MoveSelection(1);
        Assert.Equal("Benediction", Search.Selected?.Title);
        Search.MoveSelection(-5);
        Assert.Equal("Amazing Grace", Search.Selected?.Title);
        Search.MoveSelection(50);
        Assert.Equal("Welcome", Search.Selected?.Title);
    }
    // ---- C5.2e: slide count and marks ----

    private ShowSearchRow Row(string title) => Search.Results.Single(r => r.Title == title);

    private void Replace(Show show)
    {
        h.Loaded.Put(show);
        h.Search.Upsert(show);
        h.ViewModel.OnLibraryChanged();
    }

    private static readonly TriggeredAction AnAction = new() { Trigger = new ShowStarted(), Commands = [new NextSlide()] };

    private static AudioTrack SomeAudio => new() { MediaPath = LibraryRelativePath.Create("media/audio/song.mp3") };

    [Fact]
    public void CAT_001_rows_show_the_slide_count()
    {
        var grace = h.ShowTitled("Amazing Grace");
        var skipped = grace with { Slides = [.. grace.Slides.Select((s, i) => i == 0 ? s with { SkippedByDefault = true } : s)] };
        Replace(skipped);

        Assert.Equal(grace.Slides.Length, Row("Amazing Grace").SlideCount);
        Assert.Equal($"{grace.Slides.Length} slides", Row("Amazing Grace").SlidesText);

        Replace(grace with { Slides = [grace.Slides[0]] });
        Assert.Equal("1 slide", Row("Amazing Grace").SlidesText);
    }

    [Fact]
    public void CAT_001_AUD_008_ACT_001_marks()
    {
        var plain = h.ShowTitled("Doxology") with { Audio = null, Actions = [], Slides = [.. h.ShowTitled("Doxology").Slides.Select(s => s with { Actions = [] })] };

        Replace(plain);
        Assert.Equal("", Row("Doxology").Marks);
        Assert.Null(Row("Doxology").MarksToolTip);

        Replace(plain with { Audio = SomeAudio });
        Assert.Equal("♪", Row("Doxology").Marks);
        Assert.Equal("Audio", Row("Doxology").MarksToolTip);

        Replace(plain with { Actions = [AnAction] });
        Assert.Equal("⚡", Row("Doxology").Marks);
        Assert.Equal("Actions", Row("Doxology").MarksToolTip);

        Replace(plain with { Slides = [plain.Slides[0] with { Actions = [AnAction] }, .. plain.Slides.Skip(1)] });
        Assert.Equal("⚡", Row("Doxology").Marks);

        Replace(plain with { Audio = SomeAudio, Actions = [AnAction] });
        Assert.Equal("♪ ⚡", Row("Doxology").Marks);
        Assert.Equal("Audio and Actions", Row("Doxology").MarksToolTip);
    }

    [Fact]
    public void CAT_005_counts_follow_an_edit()
    {
        var doxology = h.ShowTitled("Doxology") with { Audio = null, Actions = [] };
        Replace(doxology);
        var before = Row("Doxology");

        Replace(doxology with { Slides = [.. doxology.Slides, doxology.Slides[0] with { Id = new Id<Slide>(Guid.NewGuid()) }], Audio = SomeAudio });

        Assert.Equal(before.SlideCount + 1, Row("Doxology").SlideCount);
        Assert.StartsWith("♪", Row("Doxology").Marks);
    }

    [Fact]
    public void CAT_001_a_hit_whose_show_has_gone_shows_no_count_and_no_marks()
    {
        var search = new ShowSearchViewModel(h.Search, () => h.Loaded.Categories, _ => null);

        var row = search.Results[0];
        Assert.Null(row.SlideCount);
        Assert.Equal("", row.SlidesText);
        Assert.Equal("", row.Marks);
    }

    private TagFilter TagNamed(string tag) => Search.Tags.Single(t => t.Tag == tag);

    [Fact]
    public void CAT_008_the_Tag_list_is_All_then_tags_in_use()
    {
        Assert.Equal(["All", "Communion", "Morning"], Search.Tags.Select(t => t.Label));
        Assert.Null(Search.Tag.Tag);
        Assert.True(Search.CanChangeTag);
    }

    [Fact]
    public void CAT_008_picking_a_tag_filters_the_results()
    {
        Search.Tag = TagNamed("Communion");
        Assert.Equal(["Amazing Grace", "Doxology"], Titles());

        Search.Text = "dox";
        Assert.Equal(["Doxology"], Titles());

        Search.Tag = Search.Tags[0];
        Assert.Contains("Doxology", Titles());
    }

    [Fact]
    public void CAT_008_a_tag_that_is_gone_falls_back_to_All()
    {
        Search.Tag = TagNamed("Morning");
        Assert.Equal(["Morning Light"], Titles());

        Replace(h.ShowTitled("Morning Light") with { Tags = [] });

        Assert.Null(Search.Tag.Tag);
        Assert.Equal(["All", "Communion"], Search.Tags.Select(t => t.Label));
        Assert.Equal(11, Search.Results.Count);
    }

    [Fact]
    public void CAT_008_a_new_tag_appears_in_the_list_and_the_pick_stays()
    {
        Search.Tag = TagNamed("Communion");

        Replace(h.ShowTitled("Welcome") with { Tags = ["Advent"] });

        Assert.Equal(["All", "Advent", "Communion", "Morning"], Search.Tags.Select(t => t.Label));
        Assert.Equal("Communion", Search.Tag.Tag);
        Assert.Equal(["Amazing Grace", "Doxology"], Titles());
    }

    [Fact]
    public void CAT_008_filling_a_Placeholder_sets_Tag_to_All_and_locks_it()
    {
        Search.Tag = TagNamed("Communion");

        Search.EnterFill("Response song", ShowKind.Song, null, categoryDeleted: false);

        Assert.Null(Search.Tag.Tag);
        Assert.False(Search.CanChangeTag);
        Search.Tag = TagNamed("Morning");
        Assert.Null(Search.Tag.Tag);
        Assert.Contains("Amazing Grace", Titles());
        Assert.Contains("River of Grace", Titles());

        Search.ExitFill();

        Assert.Equal("Communion", Search.Tag.Tag);
        Assert.True(Search.CanChangeTag);
        Assert.Equal(["Amazing Grace", "Doxology"], Titles());
    }

    [Fact]
    public void CAT_008_a_locked_Kind_and_Category_leave_the_Tag_changeable()
    {
        Search.Lock(ShowKind.Song, null);

        Assert.True(Search.CanChangeTag);
        Search.Tag = TagNamed("Morning");
        Assert.Equal(["Morning Light"], Titles());
    }

    [Fact]
    public void CAT_008_Reveal_clears_the_tag_when_it_hides_the_Show()
    {
        Search.Tag = TagNamed("Morning");

        Search.Reveal(SampleLibrary.AmazingGraceId);

        Assert.Null(Search.Tag.Tag);
        Assert.Equal(SampleLibrary.AmazingGraceId, Search.Selected?.ShowId);
    }

    // ---- CAT-009: the usage columns and sorting (C10.4 decisions 7, 8) ----

    private void Use(params (string Title, DateOnly LastUsed, int TimesUsed)[] uses) =>
        Search.SetUsage(uses.ToDictionary(u => h.ShowTitled(u.Title).Id, u => new ShowUseFigures(u.LastUsed, u.TimesUsed)));

    private ShowSearchRow RowOf(string title) => Search.Results.Single(r => r.Title == title);

    private static readonly string[] AllTitles = ["Amazing Grace", "Benediction", "Catechism", "Communion liturgy A", "Communion liturgy B", "Doxology", "Morning Light", "River of Grace", "Sermon outline", "Service countdown", "Welcome"];

    [Fact]
    public void CAT_009_usage_columns_only_in_the_Catalog()
    {
        Assert.True(Search.UsageColumns);
        Assert.False(new ShowSearchViewModel(h.Search, () => h.Loaded.Categories, h.Loaded.FindShow).UsageColumns);
    }

    [Fact]
    public void CAT_009_figures_fill_rows_and_never_used_is_blank()
    {
        Use(("Morning Light", new DateOnly(2026, 12, 6), 3), ("Doxology", new DateOnly(2024, 5, 5), 0));

        var light = RowOf("Morning Light");
        Assert.Equal(new DateOnly(2026, 12, 6), light.LastUsed);
        Assert.Equal(3, light.TimesUsed);
        Assert.Equal(new DateOnly(2026, 12, 6).ToString("d MMM yyyy", CultureInfo.CurrentCulture), light.LastUsedText);
        Assert.Equal("3", light.TimesUsedText);
        Assert.Equal("0", RowOf("Doxology").TimesUsedText);
        var never = RowOf("Welcome");
        Assert.Null(never.LastUsed);
        Assert.Null(never.TimesUsed);
        Assert.Equal("", never.LastUsedText);
        Assert.Equal("", never.TimesUsedText);
    }

    [Fact]
    public void CAT_009_sort_by_last_used_both_directions_never_used_last()
    {
        Use(("Welcome", new DateOnly(2026, 12, 6), 5), ("Doxology", new DateOnly(2026, 6, 7), 2), ("Morning Light", new DateOnly(2026, 11, 29), 3));

        Search.SortBy(ShowSort.LastUsed);
        Assert.Equal(ShowSort.LastUsed, Search.Sort);
        Assert.True(Search.SortDescending);
        Assert.Equal(["Welcome", "Morning Light", "Doxology", "Amazing Grace", "Benediction"], Titles()[..5]);
        Assert.Equal("Last used ▼", Search.LastUsedHeader);

        Search.SortBy(ShowSort.LastUsed);
        Assert.False(Search.SortDescending);
        Assert.Equal(["Doxology", "Morning Light", "Welcome", "Amazing Grace", "Benediction"], Titles()[..5]);
        Assert.Equal("Last used ▲", Search.LastUsedHeader);
    }

    [Fact]
    public void CAT_009_sort_by_times_used_both_directions_never_used_last()
    {
        Use(("Welcome", new DateOnly(2026, 12, 6), 5), ("Doxology", new DateOnly(2026, 6, 7), 2), ("Morning Light", new DateOnly(2026, 11, 29), 3));

        Search.SortBy(ShowSort.TimesUsed);
        Assert.Equal(["Welcome", "Morning Light", "Doxology", "Amazing Grace"], Titles()[..4]);

        Search.SortBy(ShowSort.TimesUsed);
        Assert.Equal(["Doxology", "Morning Light", "Welcome", "Amazing Grace"], Titles()[..4]);
        Assert.Equal("Service countdown", Titles()[^1]); // never-used Shows stay below, by title
    }

    [Fact]
    public void CAT_009_used_but_0_in_12_months_sorts_above_never_used()
    {
        Use(("Welcome", new DateOnly(2024, 5, 5), 0), ("Doxology", new DateOnly(2026, 6, 7), 2));

        Search.SortBy(ShowSort.TimesUsed);
        Assert.Equal(["Doxology", "Welcome", "Amazing Grace"], Titles()[..3]);

        Search.SortBy(ShowSort.TimesUsed);
        Assert.Equal(["Welcome", "Doxology", "Amazing Grace"], Titles()[..3]);
    }

    [Fact]
    public void CAT_009_sort_holds_while_typing_and_keeps_the_selection()
    {
        Use(("River of Grace", new DateOnly(2026, 12, 6), 1), ("Amazing Grace", new DateOnly(2026, 6, 7), 1));
        Search.SortBy(ShowSort.LastUsed);
        Search.Selected = RowOf("Amazing Grace");

        Search.Text = "grace";

        Assert.Equal(["River of Grace", "Amazing Grace"], Titles()[..2]);
        Assert.Equal("Amazing Grace", Search.Selected?.Title);

        Search.Kind = Search.Kinds[1];
        Assert.Equal(ShowSort.LastUsed, Search.Sort);
        Assert.Equal("Amazing Grace", Search.Selected?.Title);
    }

    [Fact]
    public void CAT_009_sort_by_title_kind_and_category_both_directions_ties_by_title()
    {
        Search.SortBy(ShowSort.Title);
        Assert.Equal(AllTitles, Titles());
        Assert.Equal("Title ▲", Search.TitleHeader);
        Search.SortBy(ShowSort.Title);
        Assert.Equal(AllTitles.Reverse(), Titles());
        Assert.Equal("Title ▼", Search.TitleHeader);

        Search.SortBy(ShowSort.Kind);
        string[] presentations = ["Benediction", "Catechism", "Communion liturgy A", "Communion liturgy B", "Sermon outline", "Service countdown", "Welcome"];
        string[] songs = ["Amazing Grace", "Doxology", "Morning Light", "River of Grace"];
        Assert.Equal([.. presentations, .. songs], Titles());
        Search.SortBy(ShowSort.Kind);
        Assert.Equal([.. songs, .. presentations], Titles());

        Search.SortBy(ShowSort.Category);
        var byCategory = Search.Results.Select(r => r.Category).ToArray();
        Assert.Equal(byCategory.Order(StringComparer.CurrentCultureIgnoreCase), byCategory);
        Assert.Equal(["Amazing Grace", "Doxology"], Search.Results.Where(r => r.Category == "Hymns").Select(r => r.Title));
        Search.SortBy(ShowSort.Category);
        byCategory = [.. Search.Results.Select(r => r.Category)];
        Assert.Equal(byCategory.OrderDescending(StringComparer.CurrentCultureIgnoreCase), byCategory);
        Assert.Equal(["Amazing Grace", "Doxology"], Search.Results.Where(r => r.Category == "Hymns").Select(r => r.Title));
    }

    [Fact]
    public void CAT_009_a_third_click_returns_to_the_search_order()
    {
        Search.Text = "grace";
        var searchOrder = Titles();

        Search.SortBy(ShowSort.Title);
        Search.SortBy(ShowSort.Title);
        Assert.NotEqual(searchOrder, Titles());
        Search.SortBy(ShowSort.Title);

        Assert.Equal(ShowSort.Search, Search.Sort);
        Assert.Equal(searchOrder, Titles());
        Assert.Equal("Title", Search.TitleHeader);
    }

    [Fact]
    public void CAT_009_another_column_starts_at_its_first_click()
    {
        Search.SortBy(ShowSort.Title);
        Search.SortBy(ShowSort.Title); // Title Z-A

        Search.SortBy(ShowSort.Kind);

        Assert.Equal(ShowSort.Kind, Search.Sort);
        Assert.False(Search.SortDescending);
        Assert.Equal("Title", Search.TitleHeader);
        Assert.Equal("Kind ▲", Search.KindHeader);
    }

    [Fact]
    public void CAT_004_search_order_keeps_title_matches_above_lyric_matches()
    {
        Search.Text = "grace";
        Search.SortBy(ShowSort.Title);
        Search.SortBy(ShowSort.Title);
        Search.SortBy(ShowSort.Title);

        Assert.Equal(["Amazing Grace", "River of Grace"], Titles()[..2]);
        Assert.All(Search.Results.Skip(2), r => Assert.Equal(ShowSearchViewModel.InLyrics, r.MatchNote));
    }
}
