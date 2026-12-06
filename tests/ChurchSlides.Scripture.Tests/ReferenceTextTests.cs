using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Tests;

/// <summary>References written for titles and reference lines (C7.2 decision 7), against the KJV sample.</summary>
public sealed class ReferenceTextTests(SampleBible sample) : IClassFixture<SampleBible>
{
    public static TheoryData<string, string> Cases() => new()
    {
        { "John 3:16-17", "John 3:16–17" },
        { "John 3:16", "John 3:16" },
        { "Rom 8:28,31-33", "Romans 8:28, 31–33" },
        { "John 3:36-4:2", "John 3:36–4:2" },
        { "John 3:16,4:1-2", "John 3:16, 4:1–2" },
        { "Jude 3", "Jude 3" },
        { "Jude 1-2,5", "Jude 1–2, 5" },
        { "Obad 3", "Obadiah 3" },
        { "Ps 23", "Psalm 23:1–6" },
        { "Ps 23-24", "Psalms 23:1–24:10" },
        { "John 3:16; Rom 5:8", "John 3:16; Romans 5:8" },
        { "Rom 8:28; 1 Cor 13:4-5", "Romans 8:28; 1 Corinthians 13:4–5" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void SCR_010_reference_text_uses_dashes_commas_and_chapters_only_when_needed(string typed, string expected)
    {
        var passage = ReferenceParser.Parse(typed, sample.Index).Passage!;

        Assert.Equal(expected, ReferenceText.For(passage, sample.Index));
    }

    [Fact]
    public void SCR_010_one_slides_verses_name_only_those_verses()
    {
        var passage = ReferenceParser.Parse("Rom 8:28-39", sample.Index).Passage!;

        Assert.Equal("Romans 8:31–33", ReferenceText.For([.. passage.Verses.Skip(3).Take(3)], sample.Index));
    }
}
