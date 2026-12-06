using System.Text;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Tests;

/// <summary>The local index cache (C7.1 decision 5).</summary>
public sealed class BibleCacheTests : IDisposable
{
    private readonly TempFolder folder = new();
    private readonly string cache;
    private readonly string xml;

    public BibleCacheTests()
    {
        Directory.CreateDirectory(folder.Path);
        cache = folder.Combine("cache", "bibles");
        xml = folder.Combine("kjv.xml");
        File.Copy(Fixtures.KjvSample, xml);
    }

    public void Dispose() => folder.Dispose();

    private BibleCacheResult Open() => BibleCache.Open(cache, "kjv", xml);

    private string IndexFile => BibleCache.IndexPath(cache, "kjv");

    private string VersesFile => BibleCache.VersesPath(cache, "kjv");

    [Fact]
    public void SCR_005_the_first_open_builds_both_files()
    {
        var result = Open();

        Assert.Null(result.Error);
        Assert.True(result.WasBuilt);
        Assert.True(File.Exists(IndexFile));
        Assert.Equal(110, File.ReadAllLines(VersesFile).Length);
        Assert.Equal("King James Version (sample)", result.Bible!.Index.BibleName);
        Assert.Equal(36, result.Bible.Index.Book(43)!.Chapter(3)!.LastVerse);
    }

    [Fact]
    public void SCR_005_the_second_open_reads_the_cache_without_reading_the_xml_again()
    {
        Open();
        var written = File.GetLastWriteTimeUtc(VersesFile);

        var again = Open();

        Assert.Null(again.Error);
        Assert.False(again.WasBuilt);
        Assert.Equal(written, File.GetLastWriteTimeUtc(VersesFile));
        Assert.Equal([1, 3, 4], again.Bible!.Index.Book(43)!.Chapters.Select(c => c.Number));
        Assert.Equal([26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39], again.Bible.Index.Book(45)!.Chapter(8)!.Verses);
    }

    [Fact]
    public void SCR_005_a_changed_xml_rebuilds()
    {
        Open();
        File.WriteAllText(xml, File.ReadAllText(xml).Replace("I shall not want.", "I lack nothing.", StringComparison.Ordinal));

        var again = Open();

        Assert.True(again.WasBuilt);
        var text = again.Bible!.ReadVerses(new Passage([new VerseKey(19, 23, 1)]));
        Assert.Equal("The LORD is my shepherd; I lack nothing.", text[0].Text);
    }

    [Fact]
    public void SCR_005_a_damaged_index_rebuilds()
    {
        Open();
        File.WriteAllText(IndexFile, "{ not json");

        Assert.True(Open().WasBuilt);
    }

    [Fact]
    public void SCR_005_a_missing_index_rebuilds()
    {
        Open();
        File.Delete(IndexFile);

        Assert.True(Open().WasBuilt);
    }

    [Fact]
    public void SCR_005_an_old_format_number_rebuilds()
    {
        Open();
        File.WriteAllText(IndexFile, File.ReadAllText(IndexFile).Replace(
            $"\"format\":{BibleCache.FormatNumber}", "\"format\":0", StringComparison.Ordinal));

        var again = Open();

        Assert.True(again.WasBuilt);
        Assert.Contains($"\"format\":{BibleCache.FormatNumber}", File.ReadAllText(IndexFile), StringComparison.Ordinal);
    }

    [Fact]
    public void SCR_005_an_index_without_its_verses_file_rebuilds()
    {
        Open();
        File.Delete(VersesFile);

        Assert.True(Open().WasBuilt);
        Assert.True(File.Exists(VersesFile));
    }

    [Fact]
    public void SCR_005_a_truncated_verses_file_rebuilds()
    {
        Open();
        File.WriteAllText(VersesFile, "short\n");

        Assert.True(Open().WasBuilt);
    }

    [Fact]
    public void SCR_005_read_verses_returns_the_text_across_a_chapter_boundary_in_passage_order()
    {
        var bible = Open().Bible!;

        var verses = bible.ReadVerses(new Passage([new VerseKey(43, 3, 36), new VerseKey(43, 4, 1), new VerseKey(19, 23, 1)]));

        Assert.Equal([new VerseKey(43, 3, 36), new VerseKey(43, 4, 1), new VerseKey(19, 23, 1)], verses.Select(v => v.Key));
        Assert.StartsWith("He that believeth on the Son", verses[0].Text);
        Assert.StartsWith("When therefore the Lord knew", verses[1].Text);
        Assert.Equal("The LORD is my shepherd; I shall not want.", verses[2].Text);
    }

    [Fact]
    public void SCR_005_verses_with_non_ascii_text_keep_their_offsets()
    {
        var path = folder.Write("accents.xml", Fixtures.Zefania((43, 1, 1, "Él créa — “tout”."), (43, 1, 2, "Deux."), (43, 2, 1, "Après.")));

        var bible = BibleCache.Open(cache, "accents", path).Bible!;

        var verses = bible.ReadVerses(new Passage([new VerseKey(43, 2, 1), new VerseKey(43, 1, 2)]));
        Assert.Equal(["Après.", "Deux."], verses.Select(v => v.Text));
        Assert.Equal(new UTF8Encoding(false).GetByteCount("Él créa — “tout”.\nDeux.\n"), bible.Index.Book(43)!.Chapter(2)!.Offset);
    }

    [Fact]
    public void SCR_005_a_missing_xml_says_it_hasnt_arrived()
    {
        var result = BibleCache.Open(cache, "later", folder.Combine("later.xml"));

        Assert.Null(result.Bible);
        Assert.Equal("The Bible file hasn't arrived yet.", result.Error);
    }

    [Fact]
    public void SCR_001_a_broken_file_leaves_no_cache_behind()
    {
        var result = BibleCache.Open(cache, "broken", Fixtures.Path("broken.xml"));

        Assert.Equal("This file isn't a Zefania XML Bible: it isn't valid XML.", result.Error);
        Assert.False(File.Exists(BibleCache.IndexPath(cache, "broken")));
        Assert.False(File.Exists(BibleCache.VersesPath(cache, "broken")));
    }
}
