using ChurchSlides.Domain.Editing;

namespace ChurchSlides.Domain.Tests;

/// <summary>New Show from text: splitting pasted words into slides (C10.7; IMP-003).</summary>
public class ShowTextTests
{
    private static string[] Labels(ShowText text) => [.. text.Slides.Select(s => s.Label)];

    private static string[][] Lines(ShowText text) => [.. text.Slides.Select(s => s.Lines.ToArray())];

    [Fact]
    public void IMP_003_blank_line_runs_split_slides_once()
    {
        var text = ShowText.Parse("one\ntwo\n\n\n\nthree\n\nfour");

        Assert.Equal([["one", "two"], ["three"], ["four"]], Lines(text));
    }

    [Fact]
    public void IMP_003_crlf_cr_and_lf_split_the_same()
    {
        var lf = Lines(ShowText.Parse("a\nb\n\nc"));

        Assert.Equal(lf, Lines(ShowText.Parse("a\r\nb\r\n\r\nc")));
        Assert.Equal(lf, Lines(ShowText.Parse("a\rb\r\rc")));
    }

    [Fact]
    public void IMP_003_leading_trailing_and_whitespace_only_lines_are_ignored()
    {
        var text = ShowText.Parse("\n  \n\t\nfirst   \nsecond\t\n   \t \nthird\n\n \n");

        Assert.Equal([["first", "second"], ["third"]], Lines(text));
    }

    [Fact]
    public void IMP_003_a_bracketed_line_is_a_title_and_starts_a_slide()
    {
        var text = ShowText.Parse("[Verse 1]\nline one\nline two\n[ Chorus ]\nsing it\n[]\nnot a title");

        Assert.Equal(["Verse 1", "Chorus"], Labels(text));
        Assert.Equal([["line one", "line two"], ["sing it", "[]", "not a title"]], Lines(text));
    }

    [Theory]
    [InlineData("Verse 1", "Verse 1")]
    [InlineData("chorus:", "chorus")]
    [InlineData("Pre-Chorus 2", "Pre-Chorus 2")]
    [InlineData("Bridge 1b", "Bridge 1b")]
    [InlineData("PRECHORUS", "PRECHORUS")]
    [InlineData("Pre Chorus", "Pre Chorus")]
    [InlineData("  Tag :", "Tag")]
    public void IMP_003_a_section_word_first_line_is_a_title(string line, string label)
    {
        var text = ShowText.Parse($"{line}\nwords here");

        var slide = Assert.Single(text.Slides);
        Assert.Equal(label, slide.Label);
        Assert.Equal(["words here"], slide.Lines.ToArray());
    }

    [Theory]
    [InlineData("Jesus")]
    [InlineData("Verse one of many")]
    [InlineData("Tag along")]
    [InlineData("Chorus of angels")]
    public void IMP_003_other_first_lines_are_lyrics(string line)
    {
        var slide = Assert.Single(ShowText.Parse($"{line}\nmore words").Slides);

        Assert.Equal("", slide.Label);
        Assert.Equal([line, "more words"], slide.Lines.ToArray());
    }

    [Fact]
    public void IMP_003_a_section_word_later_in_a_block_is_lyrics()
    {
        var slide = Assert.Single(ShowText.Parse("words first\nChorus").Slides);

        Assert.Equal(["words first", "Chorus"], slide.Lines.ToArray());
    }

    [Fact]
    public void IMP_003_text_with_no_titles_gives_untitled_slides()
    {
        var text = ShowText.Parse("Welcome everyone\n\nNotices this week\nCoffee after");

        Assert.Equal(["", ""], Labels(text));
        Assert.Null(text.Title);
    }

    [Fact]
    public void IMP_003_a_title_on_its_own_is_an_empty_slide()
    {
        var text = ShowText.Parse("Chorus\nla la\n\nVerse 2\nmore\n\nChorus");

        Assert.Equal(["Chorus", "Verse 2", "Chorus"], Labels(text));
        Assert.Empty(text.Slides[2].Lines);
    }

    [Fact]
    public void IMP_003_an_untitled_block_takes_the_previous_title()
    {
        var text = ShowText.Parse("plain start\nstill plain\n\n[Verse 1]\nfirst half\n\nsecond half\n\nChorus\nsing\n\nsing again");

        Assert.Equal(["", "Verse 1", "Verse 1", "Chorus", "Chorus"], Labels(text));
    }

    private const string SongSelectSample = """
        Morning Over Fields

        Verse 1
        The light comes over hills of green
        And every field is waking

        Chorus
        Sing out sing out
        The day is new

        Verse 2
        The rivers run to meet the sea

        CCLI Song # 7654321
        Ann Example | Ben Sample
        © 2019 Made Up Music
        For use solely with the SongSelect® Terms of Use. All rights reserved. www.ccli.com
        CCLI License # 1234567
        """;

    [Fact]
    public void IMP_003_a_songselect_style_sample_gives_title_slides_and_metadata()
    {
        var text = ShowText.Parse(SongSelectSample);

        Assert.Equal("Morning Over Fields", text.Title);
        Assert.Equal(["Verse 1", "Chorus", "Verse 2"], Labels(text));
        Assert.Equal(["The light comes over hills of green", "And every field is waking"], text.Slides[0].Lines.ToArray());
        Assert.Equal("7654321", text.CcliSongNumber);
        Assert.Equal("Ann Example, Ben Sample", text.Authors);
        Assert.Equal("2019 Made Up Music", text.Copyright);
    }

    [Fact]
    public void IMP_003_the_songselect_footer_never_becomes_slides()
    {
        var text = ShowText.Parse(SongSelectSample);

        var all = text.Slides.SelectMany(s => s.Lines.Append(s.Label)).ToList();
        Assert.DoesNotContain(all, l => l.Contains("CCLI") || l.Contains("SongSelect") || l.Contains("Example") || l.Contains('©'));
    }

    [Fact]
    public void IMP_003_a_copyright_word_is_removed_and_a_missing_authors_line_is_left_empty()
    {
        var text = ShowText.Parse("Verse\nwords\n\nCCLI Song # 42\nCopyright © 2001 Someone\nCCLI License # 9");

        Assert.Equal("42", text.CcliSongNumber);
        Assert.Null(text.Authors);
        Assert.Equal("2001 Someone", text.Copyright);
    }

    [Fact]
    public void IMP_003_a_single_first_line_is_a_slide_unless_a_title_follows()
    {
        var text = ShowText.Parse("Hello and welcome\n\nNotices");

        Assert.Null(text.Title);
        Assert.Equal(2, text.Slides.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n\n\t\r\n")]
    public void IMP_003_empty_text_gives_no_slides(string input)
    {
        var text = ShowText.Parse(input);

        Assert.Empty(text.Slides);
        Assert.Null(text.Title);
    }
}
