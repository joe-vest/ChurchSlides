using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Slide title colors: the automatic rule, chosen colors per title, and how they are saved (C10.2 decisions 1-5).</summary>
public class SlideTitleColorsTests
{
    private static Slide S(int n, string label, string? color = null) =>
        new() { Id = I<Slide>(n), Label = label, LabelColor = color };

    private static Show WithSlides(params Slide[] slides) => SampleData.Song() with { Slides = [.. slides] };

    [Theory]
    [InlineData("Verse 1", "blue")]
    [InlineData("VERSE", "blue")]
    [InlineData("Verse1", "blue")]
    [InlineData("Chorus:", "red")]
    [InlineData("Refrain", "red")]
    [InlineData("Pre-chorus", "orange")]
    [InlineData("Prechorus", "orange")]
    [InlineData("Pre chorus", null)]
    [InlineData("Bridge", "purple")]
    [InlineData("Tag", "green")]
    [InlineData("Ending", "green")]
    [InlineData("Outro", "green")]
    [InlineData("Intro", "teal")]
    [InlineData("Interlude", "teal")]
    [InlineData("Welcome", null)]
    [InlineData("", null)]
    [InlineData("  chorus  ", "red")]
    public void SHOW_009_automatic_color_follows_the_first_word(string label, string? expected) =>
        Assert.Equal(expected, SlideTitleColors.Automatic(label)?.Name);

    [Fact]
    public void SHOW_009_the_palette_has_eight_named_colors_with_white_text_readable()
    {
        Assert.Equal(["blue", "red", "orange", "purple", "green", "teal", "yellow", "pink"], SlideTitleColors.Palette.Select(c => c.Name));
        Assert.All(SlideTitleColors.Palette, c => Assert.True(ContrastWithWhite(c.Hex) >= 4.5, $"{c.Name} {c.Hex}: {ContrastWithWhite(c.Hex):0.00}"));
    }

    [Fact]
    public void SHOW_009_a_chosen_color_wins_over_the_rule()
    {
        Assert.Equal("pink", SlideTitleColors.Of(S(1, "Chorus", "pink"))?.Name);
        Assert.Equal("green", SlideTitleColors.Of(S(2, "Welcome", "green"))?.Name);
        Assert.Equal("red", SlideTitleColors.Of(S(3, "Chorus"))?.Name);
    }

    [Fact]
    public void SHOW_009_an_unknown_color_name_reads_as_automatic()
    {
        Assert.Equal("red", SlideTitleColors.Of(S(1, "Chorus", "#ff00ff"))?.Name);
        Assert.Null(SlideTitleColors.Of(S(2, "Welcome", "chartreuse")));
        Assert.Equal("teal", SlideTitleColors.Of(S(3, "Welcome", "TEAL"))?.Name); // names ignore case
    }

    [Fact]
    public void SHOW_009_setting_a_color_applies_to_every_slide_with_the_same_title()
    {
        var show = WithSlides(S(1, "Chorus"), S(2, "Verse 1"), S(3, " chorus "), S(4, "Chorus 2"), S(5, "CHORUS", "blue"));

        var colored = SlideTitleColors.SetForTitle(show, "Chorus", "pink");

        Assert.Equal(["pink", null, "pink", null, "pink"], colored.Slides.Select(s => s.LabelColor));
    }

    [Fact]
    public void SHOW_009_automatic_clears_the_color_on_every_slide_with_the_title()
    {
        var show = WithSlides(S(1, "Chorus", "pink"), S(2, "chorus", "green"), S(3, "Bridge", "pink"));

        var cleared = SlideTitleColors.SetForTitle(show, "Chorus", null);

        Assert.Equal([null, null, "pink"], cleared.Slides.Select(s => s.LabelColor));
        Assert.Same(cleared, SlideTitleColors.SetForTitle(cleared, "Chorus", null)); // nothing to change
    }

    [Fact]
    public void SHOW_009_a_chosen_color_equal_to_the_automatic_one_is_kept()
    {
        var colored = SlideTitleColors.SetForTitle(WithSlides(S(1, "Chorus")), "Chorus", "red");
        Assert.Equal("red", Assert.Single(colored.Slides).LabelColor);
    }

    [Fact]
    public void SHOW_009_an_empty_title_colors_nothing_and_a_bad_name_is_refused()
    {
        var show = WithSlides(S(1, ""), S(2, "  "));

        Assert.Same(show, SlideTitleColors.SetForTitle(show, "", "red"));
        Assert.Throws<ArgumentException>(() => SlideTitleColors.SetForTitle(show, "Chorus", "chartreuse"));
    }

    [Fact]
    public void SHOW_009_a_color_is_saved_only_when_chosen()
    {
        var plain = WithSlides(S(1, "Chorus"));
        Assert.DoesNotContain("labelColor", VersionedFile.Serialize(plain));

        var json = VersionedFile.Serialize(SlideTitleColors.SetForTitle(plain, "Chorus", "pink"));
        Assert.Contains("\"labelColor\": \"pink\"", json);
        Assert.Equal("pink", Assert.Single(VersionedFile.Deserialize<Show>(json).Value!.Slides).LabelColor);
    }

    [Fact]
    public void AUD_023_volume_defaults_to_full_and_is_written_only_when_lower()
    {
        var track = new AudioTrack { MediaPath = LibraryRelativePath.Create("media/audio/a.mp3") };
        var show = SampleData.Song() with { Audio = track };
        Assert.Equal(1, track.Volume);
        Assert.DoesNotContain("volume", VersionedFile.Serialize(show));

        var json = VersionedFile.Serialize(show with { Audio = track with { Volume = 0.6 } });
        Assert.Contains("\"volume\": 0.6", json);
        Assert.Equal(0.6, VersionedFile.Deserialize<Show>(json).Value!.Audio!.Volume);
    }

    [Fact]
    public void LIB_004_a_version_2_Show_opens_read_only_in_an_older_app()
    {
        var json = VersionedFile.Serialize(SlideTitleColors.SetForTitle(SampleData.Song(), "Chorus", "pink"));

        var result = VersionedFile.Deserialize<Show>(System.Text.Encoding.UTF8.GetBytes(json), current: 1);

        Assert.Equal((LoadStatus.ReadOnlyNewer, 2), (result.Status, result.FileVersion));
    }

    private static double ContrastWithWhite(string hex)
    {
        static double Channel(string hex, int at)
        {
            var c = Convert.ToInt32(hex.Substring(at, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        var luminance = (0.2126 * Channel(hex, 1)) + (0.7152 * Channel(hex, 3)) + (0.0722 * Channel(hex, 5));
        return 1.05 / (luminance + 0.05);
    }
}
