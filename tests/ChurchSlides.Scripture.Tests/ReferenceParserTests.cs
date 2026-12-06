using ChurchSlides.Scripture.Index;
using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Tests;

/// <summary>The KJV sample opened once for all parser tests.</summary>
public sealed class SampleBible : IDisposable
{
    private readonly TempFolder folder = new();

    public SampleBible() => Index = Fixtures.Open(folder, Fixtures.KjvSample).Index;

    public BibleIndex Index { get; }

    public void Dispose() => folder.Dispose();
}

/// <summary>Reference forms, segments and errors against the KJV sample (C7.1 decisions 7 and 8).</summary>
public sealed class ReferenceParserTests(SampleBible sample) : IClassFixture<SampleBible>
{
    private List<VerseKey> Verses(string text)
    {
        var result = ReferenceParser.Parse(text, sample.Index);
        Assert.Null(result.Error);
        return [.. result.Passage!.Verses];
    }

    private string Error(string text)
    {
        var result = ReferenceParser.Parse(text, sample.Index);
        Assert.Null(result.Passage);
        return result.Error!;
    }

    /// <summary>"43 3:16-18" → John 3:16, 3:17, 3:18; several runs joined in order.</summary>
    private static List<VerseKey> Keys(params string[] runs) =>
    [
        .. runs.SelectMany(run =>
        {
            var parts = run.Split(' ', ':', '-');
            var (book, chapter, first) = (int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
            var last = parts.Length > 3 ? int.Parse(parts[3]) : first;
            return Enumerable.Range(first, last - first + 1).Select(v => new VerseKey(book, chapter, v));
        }),
    ];

    public static TheoryData<string, string[]> Forms() => new()
    {
        { "John 3:16", ["43 3:16"] },
        { "Jn 3:16-18", ["43 3:16-18"] },
        { "John 3:16-4:2", ["43 3:16-36", "43 4:1-2"] },
        { "Ps 23", ["19 23:1-6"] },
        { "Ps 23-24", ["19 23:1-6", "19 24:1-10"] },
        { "1 Cor 13:4-7", ["46 13:4-7"] },
        { "Rom 8:28,31-39", ["45 8:28", "45 8:31-39"] },
        { "John 3:16,4:1-2", ["43 3:16", "43 4:1-2"] },
        { "Jn 1:17-18,21", ["43 1:17-18", "43 1:21"] },
        { "John 3:16-4:2,5", ["43 3:16-36", "43 4:1-2", "43 4:5"] },
        { "Ps 23,24", ["19 23:1-6", "19 24:1-10"] },
        { "Jude 3", ["65 1:3"] },
        { "Jude 1:3", ["65 1:3"] },
        { "Jude 3-5,1", ["65 1:3-5", "65 1:1"] },
        { "Obad 1-3", ["31 1:1-3"] },
        { "John 3:16–18", ["43 3:16-18"] },
        { "John 3:16—18", ["43 3:16-18"] },
        { "  john   3 : 16 -  18 , 20 ", ["43 3:16-18", "43 3:20"] },
        { "John3:16", ["43 3:16"] },
        { "I Cor 13:13", ["46 13:13"] },
        { "Psalm 23:1", ["19 23:1"] },
        { "John 3:16,16,15", ["43 3:16", "43 3:15"] },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void SCR_006_reference_forms_give_the_verses_in_the_order_typed(string text, string[] expected) =>
        Assert.Equal(Keys(expected), Verses(text));

    public static TheoryData<string, string[]> Segments() => new()
    {
        { "John 3:16; Rom 5:8", ["43 3:16", "45 5:8"] },
        { "John 3:16; 4:2", ["43 3:16", "43 4:2"] },
        { "Ps 23; 24", ["19 23:1-6", "19 24:1-10"] },
        { "Jude 3; 5", ["65 1:3", "65 1:5"] },
        { "Rom 8:28,31; 1 Cor 13:4", ["45 8:28", "45 8:31", "46 13:4"] },
        { "John 3:16; John 3:16", ["43 3:16"] },
        { "Rom 8:28; 1 Cor 13:4-5; John 3:16", ["45 8:28", "46 13:4-5", "43 3:16"] },
    };

    [Theory]
    [MemberData(nameof(Segments))]
    public void SCR_006_semicolons_separate_segments_and_comma_rules_stay_inside_one(string text, string[] expected) =>
        Assert.Equal(Keys(expected), Verses(text));

    [Fact]
    public void SCR_006_a_left_out_verse_inside_a_range_is_skipped()
    {
        using var folder = new TempFolder();
        var path = folder.Write("esv-like.xml", Fixtures.Zefania((40, 17, 20, "Twenty."), (40, 17, 21, ""), (40, 17, 22, "Twenty-two.")));
        var index = BibleCache.Open(folder.Combine("cache"), "esv", path).Bible!.Index;

        Assert.Equal(Keys("40 17:20", "40 17:22"), ReferenceParser.Parse("Matt 17:20-22", index).Passage!.Verses);
        Assert.Equal("Matthew 17:21 isn't in this Bible.", ReferenceParser.Parse("Matt 17:21", index).Error);
    }

    public static TheoryData<string, string[]> SegmentRuns() => new()
    {
        { "John 3:16; Rom 5:8", ["43 3:16", "45 5:8"] },
        { "Ps 23; 24", ["19 23:1-6", "19 24:1-10"] },
        { "Rom 8:28,31; 1 Cor 13:4-5", ["45 8:28 45 8:31", "46 13:4-5"] },
        { "John 3:16; John 3:16", ["43 3:16"] },
        { "John 3:16", ["43 3:16"] },
    };

    /// <summary>Each expected entry is one segment: its runs ("45 8:28") joined by spaces.</summary>
    [Theory]
    [MemberData(nameof(SegmentRuns))]
    public void SCR_006_SCR_020_the_passage_keeps_each_segments_verses(string text, string[] expected)
    {
        var passage = ReferenceParser.Parse(text, sample.Index).Passage!;

        var want = expected.Select(e =>
        {
            var words = e.Split(' ');
            return Keys([.. Enumerable.Range(0, words.Length / 2).Select(i => words[2 * i] + " " + words[2 * i + 1])]);
        });
        Assert.Equal(want, passage.Segments.Select(s => s.ToList()));
        Assert.Equal(passage.Verses, passage.Segments.SelectMany(s => s));
    }

    public static TheoryData<string, string> Errors() => new()
    {
        { "", "Type a Bible reference such as John 3:16." },
        { "   ", "Type a Bible reference such as John 3:16." },
        { "Jhon 3:16", "No book called 'Jhon'." },
        { "Ju 1:1", "'Ju' could be Judges or Jude." },
        { "Gen 1:1", "This Bible has no Genesis." },
        { "John 5", "John has 4 chapters." },
        { "John 2:1", "John has no chapter 2." },
        { "Jude 2:1", "Jude has 1 chapter." },
        { "John 3:37", "John 3 has 36 verses." },
        { "John 3:0", "John 3 has no verse 0." },
        { "Rom 8:1", "Romans 8:1 isn't in this Bible." },
        { "John 3:18-16", "The range 3:18-16 ends before it starts." },
        { "Ps 24-23", "The range 24-23 ends before it starts." },
        { "John 4:2-3:16", "The range 4:2-3:16 ends before it starts." },
        { "John 3:", "Expected a verse number after '3:'." },
        { "John 3:16-", "Expected a number after '3:16-'." },
        { "Rom 8:28,", "Expected a number after '8:28,'." },
        { "John", "Expected a chapter number after 'John'." },
        { "Jude", "Expected a verse number after 'Jude'." },
        { "John 3:16 17", "Expected ',' or ';' after '3:16'." },
        { "John 3.16", "'.' can't be part of a reference." },
        { "3:16", "Start with a book name, such as John 3:16." },
        { "John 3:16;", "Expected a reference after ';'." },
        { ";;", "Expected a reference before ';'." },
        { "John 3:16;;Rom 5:8", "Expected a reference after ';'." },
        { "John 3:16; Rmo 5:8", "In 'Rmo 5:8': No book called 'Rmo'." },
        { "John 3:16; 4:99", "In '4:99': John 4 has 10 verses." },
        { "John 99999999999", "John has 4 chapters." },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public void SCR_006_errors_name_the_first_problem(string text, string expected) => Assert.Equal(expected, Error(text));
}
