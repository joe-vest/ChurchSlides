using System.Text;
using ChurchSlides.Scripture.Index;

namespace ChurchSlides.Scripture.References;

/// <summary>
/// Writes verses as a reference (C7.2 decision 7): the Bible's own book name, an en dash for runs, commas for gaps,
/// chapters named when a run crosses one: <c>John 3:16–17</c>, <c>Romans 8:28, 31–33</c>, <c>John 3:36–4:2</c>,
/// <c>Jude 3</c>. A new book starts after "; ". The Psalms are "Psalm" when the verses are in one chapter.
/// </summary>
public static class ReferenceText
{

    private static readonly HashSet<int> OneChapterBooks = [31, 57, 63, 64, 65];

    public static string For(IReadOnlyList<VerseKey> verses, BibleIndex index)
    {
        ArgumentNullException.ThrowIfNull(verses);
        ArgumentNullException.ThrowIfNull(index);

        var text = new StringBuilder();
        var start = 0;
        while (start < verses.Count)
        {
            var end = start;
            while (end + 1 < verses.Count && verses[end + 1].Book == verses[start].Book)
                end++;
            if (text.Length > 0)
                text.Append("; ");
            AppendBook(text, verses, start, end, index);
            start = end + 1;
        }
        return text.ToString();
    }

    /// <summary>The whole passage: each segment's text, joined by "; " (a slide-less title such as the Show's).</summary>
    public static string For(Passage passage, BibleIndex index)
    {
        ArgumentNullException.ThrowIfNull(passage);
        return string.Join("; ", passage.Segments.Select(s => For(s, index)));
    }

    private static void AppendBook(StringBuilder text, IReadOnlyList<VerseKey> verses, int start, int end, BibleIndex index)
    {
        var number = verses[start].Book;
        var book = index.Book(number);
        var oneChapter = OneChapterBooks.Contains(number);
        var name = book?.Name ?? BookNames.EnglishName(number);
        var chapters = verses.Skip(start).Take(end - start + 1).Select(v => v.Chapter).Distinct().Count();
        if (number == 19 && chapters == 1 && name.EndsWith("Psalms", StringComparison.Ordinal))
            name = name[..^1];
        text.Append(name).Append(' ');

        int? chapter = null;
        for (var i = start; i <= end;)
        {
            var runEnd = i;
            while (runEnd < end && Follows(verses[runEnd], verses[runEnd + 1], book))
                runEnd++;
            if (i > start)
                text.Append(", ");

            var (first, last) = (verses[i], verses[runEnd]);
            if (!oneChapter && first.Chapter != chapter)
                text.Append(first.Chapter).Append(':');
            text.Append(first.Verse);
            if (runEnd > i)
            {
                text.Append('–');
                if (last.Chapter != first.Chapter)
                    text.Append(last.Chapter).Append(':');
                text.Append(last.Verse);
            }
            chapter = last.Chapter;
            i = runEnd + 1;
        }
    }

    /// <summary>True when <paramref name="next"/> is the verse after <paramref name="verse"/> in this Bible.</summary>
    private static bool Follows(VerseKey verse, VerseKey next, IndexedBook? book)
    {
        var chapter = book?.Chapter(verse.Chapter);
        if (chapter is null)
            return next.Chapter == verse.Chapter && next.Verse == verse.Verse + 1;

        var at = chapter.LineOf(verse.Verse);
        if (next.Chapter == verse.Chapter)
            return at >= 0 && at + 1 < chapter.Verses.Count && chapter.Verses[at + 1] == next.Verse;
        return verse.Verse == chapter.LastVerse
            && book!.Chapters.SkipWhile(c => c.Number != verse.Chapter).Skip(1).FirstOrDefault() is { } following
            && following.Number == next.Chapter && following.Verses[0] == next.Verse;
    }
}
