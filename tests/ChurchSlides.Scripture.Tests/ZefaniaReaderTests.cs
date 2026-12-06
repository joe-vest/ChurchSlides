using ChurchSlides.Scripture.Zefania;

namespace ChurchSlides.Scripture.Tests;

/// <summary>Reading Zefania XML a book at a time (C7.1 decisions 2-4).</summary>
public sealed class ZefaniaReaderTests : IDisposable
{
    private readonly TempFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static ZefaniaBible ReadFixture(string name)
    {
        var (bible, error) = ZefaniaReader.ReadAll(Fixtures.Path(name));
        Assert.Null(error);
        return bible!;
    }

    private static ZefaniaChapter Genesis1(ZefaniaBible bible) => bible.Books.Single(b => b.Number == 1).Chapters.Single();

    [Fact]
    public void SCR_001_the_sample_reads_books_chapters_verses_and_the_bible_name()
    {
        var bible = ReadFixture("kjv-sample.xml");

        Assert.Equal("King James Version (sample)", bible.BibleName);
        Assert.Equal([19, 31, 43, 45, 46, 65], bible.Books.Select(b => b.Number));
        var john = bible.Books.Single(b => b.Number == 43);
        Assert.Equal("John", john.Name);
        Assert.Equal([1, 3, 4], john.Chapters.Select(c => c.Number));
        var john3 = john.Chapters.Single(c => c.Number == 3);
        Assert.Equal(36, john3.Verses.Count);
        Assert.StartsWith("For God so loved the world", john3.Verses.Single(v => v.Number == 16).Text);
        Assert.Equal(110, bible.Books.Sum(b => b.Chapters.Sum(c => c.Verses.Count)));
    }

    [Fact]
    public void SCR_001_read_name_gives_the_bible_name_collapsed()
    {
        Assert.Equal("King James Version (sample)", ZefaniaReader.ReadName(Fixtures.KjvSample));
        Assert.Equal("Marked-up Test Bible", ZefaniaReader.ReadName(Fixtures.Path("marked-up.xml")));
        Assert.Null(ZefaniaReader.ReadName(Fixtures.Path("broken.xml").Replace("broken", "missing", StringComparison.Ordinal)));
    }

    [Fact]
    public void SCR_002_notes_and_cross_references_are_dropped_and_strongs_and_style_text_kept()
    {
        var verse = Genesis1(ReadFixture("marked-up.xml")).Verses.Single(v => v.Number == 1);

        Assert.Equal("In the beginning God created the heaven and the earth.", verse.Text);
    }

    [Fact]
    public void SCR_002_br_is_a_space_and_whitespace_collapses_and_trims()
    {
        var verse = Genesis1(ReadFixture("marked-up.xml")).Verses.Single(v => v.Number == 2);

        Assert.Equal("And the earth was without form, and void.", verse.Text);
    }

    [Fact]
    public void SCR_002_empty_verses_are_dropped_and_brackets_kept()
    {
        var chapter = Genesis1(ReadFixture("marked-up.xml"));

        Assert.Equal([1, 2, 5, 6], chapter.Verses.Select(v => v.Number));
        Assert.Equal("Supplied [was] words stay.", chapter.Verses[^1].Text);
    }

    [Fact]
    public void SCR_002_lower_case_element_and_attribute_names_are_read()
    {
        var genesis = ReadFixture("marked-up.xml").Books.Single(b => b.Number == 1);

        Assert.Equal("Genesis", genesis.Name);
        Assert.Equal("Gn", genesis.ShortName);
    }

    [Fact]
    public void SCR_003_books_outside_1_to_66_and_bad_numbers_are_skipped()
    {
        var bible = ReadFixture("marked-up.xml");

        // Leviticus has only an empty verse, so it has no chapters left and is dropped too.
        Assert.Equal([1, 2], bible.Books.Select(b => b.Number));
        // Chapters "0" and "two" and verses "x" and "0" are skipped.
        Assert.Equal(1, Genesis1(bible).Number);
        Assert.DoesNotContain(Genesis1(bible).Verses, v => v.Text.StartsWith("Bad", StringComparison.Ordinal) || v.Text == "Verse zero.");
    }

    [Fact]
    public void SCR_003_a_missing_bname_falls_back_to_the_english_name()
    {
        var exodus = ReadFixture("marked-up.xml").Books.Single(b => b.Number == 2);

        Assert.Equal("Exodus", exodus.Name);
        Assert.Null(exodus.ShortName);
    }

    [Fact]
    public void SCR_003_a_repeated_verse_number_keeps_the_first()
    {
        var verse = Genesis1(ReadFixture("marked-up.xml")).Verses.Single(v => v.Number == 5);

        Assert.Equal("First five.", verse.Text);
    }

    [Fact]
    public void SCR_003_a_repeated_book_keeps_the_first()
    {
        var path = folder.Write("twice.xml", Fixtures.Zefania((43, 1, 1, "First."), (40, 1, 1, "Matthew.")).Replace(
            "</XMLBIBLE>", "<BIBLEBOOK bnumber=\"43\"><CHAPTER cnumber=\"1\"><VERS vnumber=\"1\">Second.</VERS></CHAPTER></BIBLEBOOK></XMLBIBLE>",
            StringComparison.Ordinal));

        var (bible, _) = ZefaniaReader.ReadAll(path);

        Assert.Equal([43, 40], bible!.Books.Select(b => b.Number));
        Assert.Equal("First.", bible.Books[0].Chapters[0].Verses[0].Text);
    }

    [Fact]
    public void SCR_003_chapters_and_verses_come_out_in_number_order()
    {
        var path = folder.Write("order.xml", Fixtures.Zefania((43, 3, 2, "Two."), (43, 3, 1, "One."), (43, 1, 1, "Chapter one.")));

        var john = ZefaniaReader.ReadAll(path).Bible!.Books.Single();

        Assert.Equal([1, 3], john.Chapters.Select(c => c.Number));
        Assert.Equal([1, 2], john.Chapters[1].Verses.Select(v => v.Number));
    }

    [Fact]
    public void SCR_001_malformed_xml_is_refused_clearly()
    {
        var (bible, error) = ZefaniaReader.ReadAll(Fixtures.Path("broken.xml"));

        Assert.Null(bible);
        Assert.Equal("This file isn't a Zefania XML Bible: it isn't valid XML.", error!.Message);
    }

    [Fact]
    public void SCR_001_a_file_that_isnt_xml_at_all_is_refused_clearly()
    {
        var path = folder.Write("song.xml", "ID3 not xml at all");

        Assert.Equal("This file isn't a Zefania XML Bible: it isn't valid XML.", ZefaniaReader.ReadAll(path).Error!.Message);
    }

    [Fact]
    public void SCR_001_the_wrong_root_is_refused_clearly()
    {
        var path = folder.Write("osis.xml", "<?xml version=\"1.0\"?><osis><osisText/></osis>");

        Assert.Equal("This file isn't a Zefania XML Bible: it doesn't start with XMLBIBLE.", ZefaniaReader.ReadAll(path).Error!.Message);
    }

    [Fact]
    public void SCR_001_a_bible_with_no_verses_is_refused_clearly()
    {
        var path = folder.Write("empty.xml", Fixtures.Zefania((1, 1, 1, "  "), (67, 1, 1, "Apocrypha only.")));

        Assert.Equal("This file isn't a Zefania XML Bible: it has no verses.", ZefaniaReader.ReadAll(path).Error!.Message);
    }

    [Fact]
    public void SCR_001_a_dtd_reference_doesnt_fetch_anything()
    {
        // marked-up.xml names a DTD at an address that can't resolve; reading must not try to fetch it.
        Assert.Null(ZefaniaReader.ReadAll(Fixtures.Path("marked-up.xml")).Error);

        var entity = folder.Write("entity.xml",
            "<?xml version=\"1.0\"?><!DOCTYPE XMLBIBLE [<!ENTITY x SYSTEM \"file:///C:/Windows/win.ini\">]>" +
            "<XMLBIBLE><BIBLEBOOK bnumber=\"1\"><CHAPTER cnumber=\"1\"><VERS vnumber=\"1\">a &x; b</VERS></CHAPTER></BIBLEBOOK></XMLBIBLE>");
        var (bible, error) = ZefaniaReader.ReadAll(entity);
        Assert.True(error is not null || !bible!.Books[0].Chapters[0].Verses[0].Text.Contains("fonts", StringComparison.OrdinalIgnoreCase));
    }
}
