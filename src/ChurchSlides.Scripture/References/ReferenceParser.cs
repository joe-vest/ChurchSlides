using System.Globalization;
using System.Text;
using ChurchSlides.Scripture.Index;

namespace ChurchSlides.Scripture.References;

/// <summary>
/// Parses a typed Bible reference against one Bible's index (SCR-006, C7.1 decisions 7 and 8).
/// Forms: <c>Book C</c>, <c>Book C-C</c>, <c>Book C:V</c>, <c>Book C:V-V</c>, <c>Book C:V-C:V</c>, joined by commas
/// within a segment and semicolons between segments. After a comma a bare number continues the previous part's kind
/// (a verse in the chapter the previous part ended in, or a chapter). A segment without a book name stays in the
/// previous segment's book and starts with a chapter. In a one-chapter book a bare number is a verse.
/// </summary>
public static class ReferenceParser
{
    public const string EmptyError = "Type a Bible reference such as John 3:16.";

    public static ReferenceResult Parse(string text, BibleIndex index)
    {
        ArgumentNullException.ThrowIfNull(index);
        if (string.IsNullOrWhiteSpace(text))
            return ReferenceResult.Failed(EmptyError);

        var segments = text.Split(';');
        var verses = new List<VerseKey>();
        var parts = new List<IReadOnlyList<VerseKey>>();
        var seen = new HashSet<VerseKey>();
        IndexedBook? book = null;
        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i].Trim();
            if (segment.Length == 0)
                return ReferenceResult.Failed(i == 0 ? "Expected a reference before ';'." : "Expected a reference after ';'.");

            var error = new SegmentParser(segment, index, book).Parse(out book, out var found);
            if (error is not null)
                return ReferenceResult.Failed(segments.Length > 1 ? $"In '{segment}': {error}" : error);
            List<VerseKey> fresh = [.. found.Where(seen.Add)];
            if (fresh.Count > 0)
                parts.Add(fresh);
            verses.AddRange(fresh);
        }
        return new ReferenceResult(new Passage(verses) { Segments = parts }, null);
    }

    private enum TokenKind { Number, Colon, Dash, Comma }

    private readonly record struct Token(TokenKind Kind, int Value, int End);

    /// <summary>A number, or a chapter and verse when <paramref name="Verse"/> is set.</summary>
    private readonly record struct Point(int First, int? Verse);

    private sealed class SegmentParser(string segment, BibleIndex index, IndexedBook? previousBook)
    {
        private readonly List<Token> tokens = [];
        private string numbers = "";
        private string bookText = "";
        private int position;

        public string? Parse(out IndexedBook? book, out List<VerseKey> verses)
        {
            book = previousBook;
            verses = [];

            var nameLength = NameLength(segment);
            if (nameLength > 0)
            {
                bookText = segment[..nameLength].Trim();
                var match = index.Names.Find(bookText);
                if (match.Error is not null)
                    return match.Error;
                book = index.Book(match.Number!.Value);
                if (book is null)
                    return $"This Bible has no {BookNames.EnglishName(match.Number.Value)}.";
            }
            else if (book is null)
            {
                return "Start with a book name, such as John 3:16.";
            }

            numbers = segment[nameLength..].Trim();
            if (Tokenize() is { } tokenError)
                return tokenError;
            if (tokens.Count == 0)
                return $"Expected a {(book.IsOneChapter ? "verse" : "chapter")} number after '{bookText}'.";
            return Parts(book, verses);
        }

        /// <summary>Length of the book name at the start: letters, or 1-3 digits then letters, up to the next digit.</summary>
        private static int NameLength(string text)
        {
            var i = 0;
            while (i < text.Length && char.IsDigit(text[i]))
                i++;
            if (i > 0)
            {
                while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == '.'))
                    i++;
                if (i == text.Length || !char.IsLetter(text[i]))
                    return 0;
            }
            else if (!char.IsLetter(text[0]))
            {
                return 0;
            }
            while (i < text.Length && !char.IsDigit(text[i]))
                i++;
            return i;
        }

        private string? Tokenize()
        {
            for (var i = 0; i < numbers.Length;)
            {
                var c = numbers[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                }
                else if (char.IsAsciiDigit(c))
                {
                    var start = i;
                    while (i < numbers.Length && char.IsAsciiDigit(numbers[i]))
                        i++;
                    var value = int.TryParse(numbers.AsSpan(start, i - start), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                        ? n
                        : int.MaxValue;
                    tokens.Add(new Token(TokenKind.Number, value, i));
                }
                else
                {
                    TokenKind? kind = c switch
                    {
                        ':' => TokenKind.Colon,
                        ',' => TokenKind.Comma,
                        '-' or '‐' or '‑' or '‒' or '–' or '—' => TokenKind.Dash,
                        _ => null,
                    };
                    if (kind is null)
                        return $"'{c}' can't be part of a reference.";
                    tokens.Add(new Token(kind.Value, 0, ++i));
                }
            }
            return null;
        }

        private string? Parts(IndexedBook book, List<VerseKey> verses)
        {
            var verseMode = book.IsOneChapter;
            var chapter = book.Chapters[0].Number;
            while (true)
            {
                var partStart = position;
                if (ReadPoint(out var start) is { } startError)
                    return startError;
                Point? end = null;
                if (Next(TokenKind.Dash))
                {
                    if (ReadPoint(out var endPoint) is { } endError)
                        return endError;
                    end = endPoint;
                }
                var partText = Compact(numbers[(partStart == 0 ? 0 : tokens[partStart - 1].End)..tokens[position - 1].End]);

                // A bare number is a verse in the current chapter in verse mode, else a whole chapter.
                var startIsVerse = start.Verse is not null || verseMode;
                var (c1, v1) = start.Verse is { } sv ? (start.First, sv) : verseMode ? (chapter, start.First) : (start.First, (int?)null);
                var (c2, v2) = end switch
                {
                    null => (c1, v1),
                    { Verse: { } ev } e => (e.First, ev),
                    { } e when startIsVerse => (c1, e.First),
                    { } e => (e.First, (int?)null),
                };

                if (Collect(book, c1, v1, c2, v2, end is null, partText, verses) is { } rangeError)
                    return rangeError;

                verseMode = startIsVerse || end?.Verse is not null;
                chapter = c2;
                if (position == tokens.Count)
                    return null;
                if (!Next(TokenKind.Comma))
                    return $"Expected ',' or ';' after '{TextBefore(position)}'.";
            }
        }

        private string? ReadPoint(out Point point)
        {
            point = default;
            if (!Next(TokenKind.Number, out var first))
                return ExpectedNumber("");
            if (!Next(TokenKind.Colon))
            {
                point = new Point(first, null);
                return null;
            }
            if (!Next(TokenKind.Number, out var verse))
                return ExpectedNumber("verse ");
            point = new Point(first, verse);
            return null;
        }

        private string ExpectedNumber(string kind)
        {
            var before = TextBefore(position);
            return before.Length == 0
                ? $"Expected a number after '{bookText}'."
                : $"Expected a {kind}number after '{before}'.";
        }

        private string TextBefore(int tokenIndex) => tokenIndex == 0 ? "" : Compact(numbers[..tokens[tokenIndex - 1].End]);

        private bool Next(TokenKind kind) => Next(kind, out _);

        private bool Next(TokenKind kind, out int value)
        {
            value = 0;
            if (position >= tokens.Count || tokens[position].Kind != kind)
                return false;
            value = tokens[position++].Value;
            return true;
        }

        private static string Compact(string text)
        {
            var compact = new StringBuilder(text.Length);
            foreach (var c in text.Trim().TrimStart(','))
            {
                if (!char.IsWhiteSpace(c))
                    compact.Append(c);
            }
            return compact.ToString();
        }
    }

    /// <summary>Checks the part's chapters and verses against the book and adds its verses, or says what is wrong.</summary>
    private static string? Collect(IndexedBook book, int c1, int? v1, int c2, int? v2, bool single, string partText, List<VerseKey> verses)
    {
        if (CheckPoint(book, c1, v1) is { } startError)
            return startError;
        if (!single && CheckPoint(book, c2, v2) is { } endError)
            return endError;
        if (c2 < c1 || (c2 == c1 && (v1 ?? 0) > (v2 ?? int.MaxValue)))
            return $"The range {partText} ends before it starts.";

        var before = verses.Count;
        foreach (var chapter in book.Chapters.Where(c => c.Number >= c1 && c.Number <= c2))
        {
            foreach (var verse in chapter.Verses)
            {
                if ((chapter.Number > c1 || verse >= (v1 ?? 0)) && (chapter.Number < c2 || verse <= (v2 ?? int.MaxValue)))
                    verses.Add(new VerseKey(book.Number, chapter.Number, verse));
            }
        }
        return verses.Count > before ? null : $"{book.Name} {partText} isn't in this Bible.";
    }

    private static string? CheckPoint(IndexedBook book, int chapterNumber, int? verse)
    {
        var chapter = book.Chapter(chapterNumber);
        if (chapter is null)
        {
            return chapterNumber > book.LastChapter
                ? $"{book.Name} has {book.LastChapter} {(book.LastChapter == 1 ? "chapter" : "chapters")}."
                : $"{book.Name} has no chapter {chapterNumber}.";
        }
        if (verse is { } v && v > chapter.LastVerse)
            return $"{book.Name} {chapterNumber} has {chapter.LastVerse} {(chapter.LastVerse == 1 ? "verse" : "verses")}.";
        if (verse is 0)
            return $"{book.Name} {chapterNumber} has no verse 0.";
        return null;
    }
}
