using ChurchSlides.Scripture.Text;

namespace ChurchSlides.Scripture.Tests;

/// <summary>Verse text on slides (C7.2 decision 4), cases from the owner's NKJV and ESV.</summary>
public sealed class ScriptureTextTests
{
    public static TheoryData<string, string> Brackets() => new()
    {
        { "And the Word [was] with God.", "And the Word was with God." },
        { "[I] am the LORD.", "I am the LORD." },
        { "and [it was] good, [very] good", "and it was good, very good" },
        { "[THE EARLIEST MANUSCRIPTS DO NOT INCLUDE 7:53-8:11.]", "[THE EARLIEST MANUSCRIPTS DO NOT INCLUDE 7:53-8:11.]" },
        { "[[Now when he rose early", "[[Now when he rose early" },
        { "to all creation.]]", "to all creation.]]" },
        { "an open [bracket never closed", "an open [bracket never closed" },
        { "", "" },
    };

    [Theory]
    [MemberData(nameof(Brackets))]
    public void SCR_002_supplied_words_lose_their_brackets_and_notes_keep_theirs(string verse, string expected) =>
        Assert.Equal(expected, ScriptureText.ForSlide(verse));

    public static TheoryData<string, string> Spaces() => new()
    {
        { "A PSALM OF DAVID.The LORD is my shepherd", "A PSALM OF DAVID. The LORD is my shepherd" },
        { "Praise the LORD!Praise the LORD", "Praise the LORD! Praise the LORD" },
        { "Selah?Who; then:Why", "Selah? Who; then: Why" },
        { "John 3:16 and 10.5", "John 3:16 and 10.5" },
        { "He said, \"Come.\"Then", "He said, \"Come.\"Then" },
        { "Already. Spaced.", "Already. Spaced." },
    };

    [Theory]
    [MemberData(nameof(Spaces))]
    public void SCR_002_a_space_is_added_after_sentence_marks_when_a_letter_follows(string verse, string expected) =>
        Assert.Equal(expected, ScriptureText.ForSlide(verse));
}
