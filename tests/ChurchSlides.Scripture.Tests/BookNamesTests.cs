using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Tests;

/// <summary>Book names and abbreviations for the reference parser (C7.1 decision 6).</summary>
public sealed class BookNamesTests
{
    private static int? Number(string typed, BookNames? names = null) => (names ?? BookNames.English).Find(typed).Number;

    public static TheoryData<int> AllBooks() => [.. Enumerable.Range(1, 66)];

    [Theory]
    [MemberData(nameof(AllBooks))]
    public void SCR_006_every_listed_name_and_abbreviation_resolves_to_its_book(int book)
    {
        foreach (var entry in BookNames.TableEntries(book))
        {
            Assert.Equal(book, Number(entry));
            Assert.Equal(book, Number(entry.ToUpperInvariant() + "."));
        }
    }

    [Theory]
    [InlineData("1 Cor")]
    [InlineData("1Cor")]
    [InlineData("I Cor")]
    [InlineData("ICor")]
    [InlineData("1 cor.")]
    [InlineData("1 Corinthians")]
    [InlineData("1 Corin")]
    public void SCR_006_numbered_books_take_digits_or_roman_numerals_with_or_without_a_space(string typed) =>
        Assert.Equal(46, Number(typed));

    [Theory]
    [InlineData("II Kings", 12)]
    [InlineData("III John", 64)]
    [InlineData("iii jn", 64)]
    [InlineData("2 Jn", 63)]
    [InlineData("Isa", 23)]
    [InlineData("Isaiah", 23)]
    [InlineData("Job", 18)]
    public void SCR_006_roman_numerals_dont_get_in_the_way_of_books_starting_with_i_or_j(string typed, int book) =>
        Assert.Equal(book, Number(typed));

    [Theory]
    [InlineData("Psalm")]
    [InlineData("Psalms")]
    [InlineData("ps")]
    public void SCR_006_psalm_and_psalms_both_work(string typed) => Assert.Equal(19, Number(typed));

    [Fact]
    public void SCR_006_the_bibles_own_names_work_too()
    {
        var names = new BookNames([(43, "Johannes", "Joh"), (1, "1. Mose", "1Mo")]);

        Assert.Equal(43, Number("Johannes", names));
        Assert.Equal(1, Number("1. Mose", names));
        Assert.Equal(1, Number("1Mo", names));
        Assert.Equal(43, Number("John", names));
        Assert.Equal(43, Number("Johan", names));
    }

    [Theory]
    [InlineData("Philip", 50)]
    [InlineData("Phil", 50)]
    [InlineData("Philem", 57)]
    [InlineData("Deuter", 5)]
    [InlineData("Revel", 66)]
    [InlineData("Song of S", 22)]
    public void SCR_006_an_unlisted_name_matches_when_it_starts_exactly_one_book(string typed, int book) =>
        Assert.Equal(book, Number(typed));

    [Fact]
    public void SCR_006_an_ambiguous_start_names_the_books_it_could_be()
    {
        var match = BookNames.English.Find("Ju");

        Assert.Null(match.Number);
        Assert.Equal("'Ju' could be Judges or Jude.", match.Error);
    }

    [Fact]
    public void SCR_006_a_short_unique_start_isnt_enough()
    {
        Assert.Equal("No book called 'Ep'.", BookNames.English.Find("Ep").Error);
        Assert.Null(BookNames.English.Find("Ze").Number);
    }

    [Fact]
    public void SCR_006_an_unknown_name_says_so()
    {
        var match = BookNames.English.Find(" Jhon ");

        Assert.Null(match.Number);
        Assert.Equal("No book called 'Jhon'.", match.Error);
    }
}
