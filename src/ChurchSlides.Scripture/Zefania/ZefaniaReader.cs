using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using ChurchSlides.Scripture.References;

namespace ChurchSlides.Scripture.Zefania;

/// <summary>One verse as read from a Zefania file: its number and plain text (C7.1 decision 3).</summary>
public sealed record ZefaniaVerse(int Number, string Text);

/// <summary>One chapter, verses in number order.</summary>
public sealed record ZefaniaChapter(int Number, IReadOnlyList<ZefaniaVerse> Verses);

/// <summary>One book of the 66 with at least one verse: its number (1-66), display name and optional short name, chapters in number order.</summary>
public sealed record ZefaniaBook(int Number, string Name, string? ShortName, IReadOnlyList<ZefaniaChapter> Chapters);

/// <summary>Why a file can't be read as a Bible (SCR-001).</summary>
public sealed record ZefaniaError(string Message);

/// <summary>Everything read from a file, for tests and small files; <see cref="ZefaniaReader.Read"/> streams instead.</summary>
public sealed record ZefaniaBible(string? BibleName, IReadOnlyList<ZefaniaBook> Books);

/// <summary>
/// Reads a Zefania XML Bible a book at a time (SCR-001..003, C7.1 decisions 2-4): an <see cref="XmlReader"/>
/// walks the file and each BIBLEBOOK is read with <see cref="XNode.ReadFrom"/>, so the whole file is never one
/// document in memory. DTDs are ignored and nothing outside the file is fetched. Names compare case-insensitively.
/// </summary>
public static class ZefaniaReader
{
    public const int BookCount = 66;

    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Ignore,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
        CloseInput = true,
    };

    /// <summary>
    /// Reads the file, handing each kept book to <paramref name="onBook"/> in file order. Returns null when the file
    /// is a Bible with at least one verse, else the reason. Books may already have been handed over when an error is
    /// returned, so a caller writing them out discards what it wrote.
    /// </summary>
    public static ZefaniaError? Read(string path, Action<ZefaniaBook> onBook, Action<string?>? onBibleName = null)
    {
        ArgumentNullException.ThrowIfNull(onBook);
        try
        {
            using var reader = XmlReader.Create(path, Settings);
            reader.MoveToContent();
            if (!Is(reader.LocalName, "XMLBIBLE"))
                return NotABible("it doesn't start with XMLBIBLE");
            onBibleName?.Invoke(BibleNameAttribute(reader));

            var seen = new HashSet<int>();
            var verses = 0;
            reader.Read();
            while (!reader.EOF)
            {
                if (reader.NodeType == XmlNodeType.Element && Is(reader.LocalName, "BIBLEBOOK"))
                {
                    var book = ToBook((XElement)XNode.ReadFrom(reader));
                    if (book is not null && seen.Add(book.Number))
                    {
                        verses += book.Chapters.Sum(c => c.Verses.Count);
                        onBook(book);
                    }
                }
                else
                {
                    reader.Read();
                }
            }

            return verses == 0 ? NotABible("it has no verses") : null;
        }
        catch (XmlException)
        {
            return NotABible("it isn't valid XML");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ZefaniaError($"The Bible file couldn't be read: {ex.Message}");
        }
    }

    /// <summary>Reads the whole file into memory. For tests and checks; the cache streams with <see cref="Read"/>.</summary>
    public static (ZefaniaBible? Bible, ZefaniaError? Error) ReadAll(string path)
    {
        var books = new List<ZefaniaBook>();
        string? name = null;
        var error = Read(path, books.Add, n => name = n);
        return error is null ? (new ZefaniaBible(name, books), null) : (null, error);
    }

    /// <summary>The root's <c>biblename</c>, the default display name on import (SCR-004), or null if absent or unreadable.</summary>
    public static string? ReadName(string path)
    {
        try
        {
            using var reader = XmlReader.Create(path, Settings);
            reader.MoveToContent();
            return Is(reader.LocalName, "XMLBIBLE") ? BibleNameAttribute(reader) : null;
        }
        catch (Exception ex) when (ex is XmlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static ZefaniaError NotABible(string why) => new($"This file isn't a Zefania XML Bible: {why}.");

    private static string? BibleNameAttribute(XmlReader reader)
    {
        for (var more = reader.MoveToFirstAttribute(); more; more = reader.MoveToNextAttribute())
        {
            if (Is(reader.LocalName, "biblename"))
            {
                var value = VerseText.Collapse(reader.Value);
                reader.MoveToElement();
                return value.Length == 0 ? null : value;
            }
        }
        reader.MoveToElement();
        return null;
    }

    private static ZefaniaBook? ToBook(XElement element)
    {
        var number = PositiveNumber(element, "bnumber");
        if (number is null or > BookCount)
            return null;

        var chapters = new SortedDictionary<int, ZefaniaChapter>();
        foreach (var chapterElement in Children(element, "CHAPTER"))
        {
            var chapterNumber = PositiveNumber(chapterElement, "cnumber");
            if (chapterNumber is null || chapters.ContainsKey(chapterNumber.Value))
                continue;
            var verses = new SortedDictionary<int, ZefaniaVerse>();
            foreach (var verseElement in Children(chapterElement, "VERS"))
            {
                var verseNumber = PositiveNumber(verseElement, "vnumber");
                if (verseNumber is null || verses.ContainsKey(verseNumber.Value))
                    continue;
                var text = VerseText.Of(verseElement);
                if (text.Length > 0)
                    verses.Add(verseNumber.Value, new ZefaniaVerse(verseNumber.Value, text));
            }
            if (verses.Count > 0)
                chapters.Add(chapterNumber.Value, new ZefaniaChapter(chapterNumber.Value, [.. verses.Values]));
        }

        if (chapters.Count == 0)
            return null;
        var name = NonBlank(Attribute(element, "bname")) ?? BookNames.EnglishName(number.Value);
        return new ZefaniaBook(number.Value, name, NonBlank(Attribute(element, "bsname")), [.. chapters.Values]);
    }

    private static IEnumerable<XElement> Children(XElement parent, string name) =>
        parent.Elements().Where(e => Is(e.Name.LocalName, name));

    internal static bool Is(string actual, string expected) => string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);

    private static string? Attribute(XElement element, string name) =>
        element.Attributes().FirstOrDefault(a => Is(a.Name.LocalName, name))?.Value;

    private static int? PositiveNumber(XElement element, string attribute) =>
        int.TryParse(Attribute(element, attribute)?.Trim(), NumberStyles.None,
            CultureInfo.InvariantCulture, out var n) && n > 0 ? n : null;

    private static string? NonBlank(string? value)
    {
        var collapsed = value is null ? "" : VerseText.Collapse(value);
        return collapsed.Length == 0 ? null : collapsed;
    }
}
