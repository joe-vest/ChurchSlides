using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Index;

/// <summary>One chapter in the index: where its first verse line starts in the verses file, and its verse numbers in order.</summary>
public sealed record IndexedChapter(int Number, long Offset, IReadOnlyList<int> Verses)
{
    public int LastVerse => Verses[^1];

    /// <summary>The verse's line within the chapter, or a negative number if this Bible doesn't have it.</summary>
    public int LineOf(int verse)
    {
        int low = 0, high = Verses.Count - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (Verses[middle] == verse)
                return middle;
            if (Verses[middle] < verse)
                low = middle + 1;
            else
                high = middle - 1;
        }
        return -1;
    }
}

/// <summary>One book in the index, chapters in number order.</summary>
public sealed record IndexedBook(int Number, string Name, string? ShortName, IReadOnlyList<IndexedChapter> Chapters)
{
    public int LastChapter => Chapters[^1].Number;

    public bool IsOneChapter => Chapters.Count == 1;

    public IndexedChapter? Chapter(int number) => Chapters.FirstOrDefault(c => c.Number == number);
}

/// <summary>
/// A Bible's books, chapters and verse numbers with the byte offset of each chapter in the verses file
/// (SCR-005, C7.1 decision 5). Small enough to keep in memory; the verse text itself stays on disk.
/// </summary>
public sealed class BibleIndex
{
    private readonly Dictionary<int, IndexedBook> byNumber;
    private BookNames? names;

    public BibleIndex(string? bibleName, IReadOnlyList<IndexedBook> books)
    {
        ArgumentNullException.ThrowIfNull(books);
        BibleName = bibleName;
        Books = books;
        byNumber = books.ToDictionary(b => b.Number);
    }

    /// <summary>The file's <c>biblename</c>, if it has one.</summary>
    public string? BibleName { get; }

    /// <summary>Books in file order.</summary>
    public IReadOnlyList<IndexedBook> Books { get; }

    public IndexedBook? Book(int number) => byNumber.GetValueOrDefault(number);

    /// <summary>Our English names plus this Bible's own (C7.1 decision 6).</summary>
    public BookNames Names => names ??= new BookNames(Books.Select(b => (b.Number, b.Name, b.ShortName)));
}
