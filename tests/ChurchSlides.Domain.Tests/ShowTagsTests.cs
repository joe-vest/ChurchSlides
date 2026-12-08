using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Tests;

/// <summary>Tags are tidied when added and keep one spelling across the Catalog (C10.2 decision 8).</summary>
public class ShowTagsTests
{
    private static Show Tagged(params string[] tags) => SampleData.Song() with { Tags = [.. tags] };

    [Theory]
    [InlineData("  Christmas   Eve ", "Christmas Eve")]
    [InlineData("\tEaster\n", "Easter")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void CAT_008_tidy_trims_and_collapses_spaces(string? typed, string expected) =>
        Assert.Equal(expected, ShowTags.Tidy(typed));

    [Fact]
    public void CAT_008_tags_are_tidied_and_sorted()
    {
        var show = ShowTags.Add(Tagged("hymn"), "  Easter  Sunday , advent,, ", []);

        Assert.Equal(["advent", "Easter Sunday", "hymn"], show.Tags.ToArray());
    }

    [Fact]
    public void CAT_008_a_typed_tag_takes_the_spelling_in_use()
    {
        var show = ShowTags.Add(Tagged(), "christmas, noel", ["Christmas", "Noël"]);

        Assert.Equal(["Christmas", "Noël"], show.Tags.ToArray());
    }

    [Fact]
    public void CAT_008_a_duplicate_tag_is_not_added()
    {
        var show = Tagged("Communion", "Noël");

        Assert.Same(show, ShowTags.Add(show, "communion", []));
        Assert.Same(show, ShowTags.Add(show, "NOEL", ["Noel"]));
        Assert.Same(show, ShowTags.Add(show, " , ", []));
        Assert.Equal(["Communion", "Easter", "Noël"], ShowTags.Add(show, "Easter, easter", []).Tags.ToArray());
    }

    [Fact]
    public void CAT_008_removing_a_tag_ignores_case_and_accents()
    {
        var show = Tagged("Communion", "Noël");

        Assert.Equal(["Communion"], ShowTags.Remove(show, "noel").Tags.ToArray());
        Assert.Same(show, ShowTags.Remove(show, "Easter"));
    }
}
