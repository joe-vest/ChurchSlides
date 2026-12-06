using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChurchSlides.Scripture.References;
using ChurchSlides.Scripture.Zefania;

namespace ChurchSlides.Scripture.Index;

/// <summary>An opened Bible, or why it couldn't be opened. <see cref="WasBuilt"/> says whether the XML was read this time.</summary>
public sealed record BibleCacheResult(BibleCache? Bible, string? Error, bool WasBuilt = false);

/// <summary>
/// A Bible's local index cache (SCR-005, LIB-008, C7.1 decision 5) in <c>cache/bibles/</c>: <c>{id}.verses</c> (UTF-8,
/// one verse per line, in order) and <c>{id}.index.json</c> (format number, SHA-256 of the Library XML, books,
/// chapters, byte offsets and verse numbers). The index stays in memory; verse text is read from disk when a passage
/// is wanted. The cache is rebuilt when either file is missing or unreadable, the format differs, or the XML's hash
/// differs. The index is written last, so a half-built cache counts as missing.
/// </summary>
public sealed class BibleCache
{
    public const int FormatNumber = 1;

    public const string NotArrived = "The Bible file hasn't arrived yet.";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string versesPath;

    private BibleCache(BibleIndex index, string versesPath)
    {
        Index = index;
        this.versesPath = versesPath;
    }

    public BibleIndex Index { get; }

    public static string VersesPath(string cacheFolder, string id) => Path.Combine(cacheFolder, id + ".verses");

    public static string IndexPath(string cacheFolder, string id) => Path.Combine(cacheFolder, id + ".index.json");

    /// <summary>Opens the cache for Bible <paramref name="id"/>, building it from <paramref name="xmlPath"/> when it is missing, damaged, old or stale.</summary>
    public static BibleCacheResult Open(string cacheFolder, string id, string xmlPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(cacheFolder);
        ArgumentException.ThrowIfNullOrEmpty(id);
        if (!File.Exists(xmlPath))
            return new BibleCacheResult(null, NotArrived);

        string hash;
        try
        {
            using var xml = File.OpenRead(xmlPath);
            hash = Convert.ToHexStringLower(SHA256.HashData(xml));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new BibleCacheResult(null, $"The Bible file couldn't be read: {ex.Message}");
        }

        var versesPath = VersesPath(cacheFolder, id);
        var cached = TryLoad(IndexPath(cacheFolder, id), versesPath, hash);
        if (cached is not null)
            return new BibleCacheResult(new BibleCache(cached, versesPath), null);

        try
        {
            return Build(cacheFolder, id, xmlPath, hash);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new BibleCacheResult(null, $"The Bible's cache couldn't be written: {ex.Message}");
        }
    }

    /// <summary>The text of each verse of <paramref name="passage"/>, in the passage's order.</summary>
    public IReadOnlyList<(VerseKey Key, string Text)> ReadVerses(Passage passage)
    {
        ArgumentNullException.ThrowIfNull(passage);
        var texts = new Dictionary<VerseKey, string>();
        foreach (var group in passage.Verses.GroupBy(v => (v.Book, v.Chapter)))
        {
            var chapter = Index.Book(group.Key.Book)?.Chapter(group.Key.Chapter)
                ?? throw new ArgumentException($"The Bible has no chapter {group.Key.Book}:{group.Key.Chapter}.", nameof(passage));
            var lines = group.ToDictionary(v => v, v => chapter.LineOf(v.Verse) is var line and >= 0
                ? line
                : throw new ArgumentException($"The Bible has no verse {v}.", nameof(passage)));
            var read = ReadLines(chapter.Offset, lines.Values.Max() + 1);
            foreach (var (verse, line) in lines)
                texts[verse] = read[line];
        }

        return [.. passage.Verses.Select(v => (v, texts[v]))];
    }

    private List<string> ReadLines(long offset, int count)
    {
        using var stream = new FileStream(versesPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096);
        stream.Seek(offset, SeekOrigin.Begin);
        using var reader = new StreamReader(stream, Utf8);
        var lines = new List<string>(count);
        while (lines.Count < count)
            lines.Add(reader.ReadLine() ?? throw new InvalidDataException("The Bible's cache ends early."));
        return lines;
    }

    private static BibleIndex? TryLoad(string indexPath, string versesPath, string hash)
    {
        try
        {
            if (!File.Exists(indexPath) || !File.Exists(versesPath))
                return null;
            var file = JsonSerializer.Deserialize(File.ReadAllBytes(indexPath), CacheJsonContext.Default.IndexFile);
            if (file is null || file.Format != FormatNumber || file.XmlSha256 != hash || file.Books is null
                || new FileInfo(versesPath).Length != file.VersesLength)
                return null;
            var books = file.Books.Select(b => new IndexedBook(b.Number, b.Name ?? throw Damaged(), b.ShortName,
                [.. (b.Chapters ?? throw Damaged()).Select(c =>
                    new IndexedChapter(c.Number, c.Offset, VerseRanges.Parse(c.Verses ?? throw Damaged())))])).ToList();
            return books.Count == 0 || books.Any(b => b.Chapters.Count == 0 || b.Chapters.Any(c => c.Verses.Count == 0))
                ? null
                : new BibleIndex(file.BibleName, books);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            return null;
        }
    }

    private static FormatException Damaged() => new("The Bible's cache index is damaged.");

    private static BibleCacheResult Build(string cacheFolder, string id, string xmlPath, string hash)
    {
        Directory.CreateDirectory(cacheFolder);
        var indexPath = IndexPath(cacheFolder, id);
        var versesPath = VersesPath(cacheFolder, id);
        File.Delete(indexPath);

        var books = new List<IndexedBook>();
        string? bibleName = null;
        long offset = 0;
        ZefaniaError? error;
        using (var verses = new FileStream(versesPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            error = ZefaniaReader.Read(xmlPath, book =>
            {
                var chapters = new List<IndexedChapter>(book.Chapters.Count);
                foreach (var chapter in book.Chapters)
                {
                    chapters.Add(new IndexedChapter(chapter.Number, offset, [.. chapter.Verses.Select(v => v.Number)]));
                    foreach (var verse in chapter.Verses)
                    {
                        var bytes = Utf8.GetBytes(verse.Text + "\n");
                        verses.Write(bytes);
                        offset += bytes.Length;
                    }
                }
                books.Add(new IndexedBook(book.Number, book.Name, book.ShortName, chapters));
            }, name => bibleName = name);
        }

        if (error is not null)
        {
            File.Delete(versesPath);
            return new BibleCacheResult(null, error.Message);
        }

        var file = new IndexFile(FormatNumber, hash, bibleName, offset,
            [.. books.Select(b => new IndexFileBook(b.Number, b.Name, b.ShortName,
                [.. b.Chapters.Select(c => new IndexFileChapter(c.Number, c.Offset, VerseRanges.Format(c.Verses)))]))]);
        var temp = indexPath + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(file, CacheJsonContext.Default.IndexFile));
        File.Move(temp, indexPath, overwrite: true);
        return new BibleCacheResult(new BibleCache(new BibleIndex(bibleName, books), versesPath), null, WasBuilt: true);
    }
}

/// <summary>Verse numbers written compactly in the index: "1-16,18-31".</summary>
internal static class VerseRanges
{
    public static string Format(IReadOnlyList<int> verses)
    {
        var text = new StringBuilder();
        for (var i = 0; i < verses.Count;)
        {
            var end = i;
            while (end + 1 < verses.Count && verses[end + 1] == verses[end] + 1)
                end++;
            if (text.Length > 0)
                text.Append(',');
            text.Append(CultureInfo.InvariantCulture, $"{verses[i]}");
            if (end > i)
                text.Append(CultureInfo.InvariantCulture, $"-{verses[end]}");
            i = end + 1;
        }
        return text.ToString();
    }

    public static List<int> Parse(string text)
    {
        var verses = new List<int>();
        foreach (var part in text.Split(','))
        {
            var ends = part.Split('-');
            var first = int.Parse(ends[0], NumberStyles.None, CultureInfo.InvariantCulture);
            var last = ends.Length == 2 ? int.Parse(ends[1], NumberStyles.None, CultureInfo.InvariantCulture) : first;
            if (ends.Length > 2 || first < 1 || last < first || (verses.Count > 0 && first <= verses[^1]))
                throw new FormatException($"Bad verse list '{text}'.");
            for (var v = first; v <= last; v++)
                verses.Add(v);
        }
        return verses;
    }
}

internal sealed record IndexFile(int Format, string XmlSha256, string? BibleName, long VersesLength, List<IndexFileBook> Books);

internal sealed record IndexFileBook(int Number, string Name, string? ShortName, List<IndexFileChapter> Chapters);

internal sealed record IndexFileChapter(int Number, long Offset, string Verses);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(IndexFile))]
internal sealed partial class CacheJsonContext : JsonSerializerContext;
