using System.Globalization;
using System.Text;
using ChurchSlides.Scripture.Zefania;

namespace ChurchSlides.Scripture.References;

/// <summary>A typed book name resolved to a book number (1-66), or why it couldn't be.</summary>
public sealed record BookMatch(int? Number, string? Error);

/// <summary>
/// Book names for the reference parser (SCR-006, C7.1 decision 6): our English table of the 66 books with common
/// abbreviations, plus a Bible's own <c>bname</c> and <c>bsname</c>. A number prefix may be 1/2/3 or I/II/III, with or
/// without a space. Matching ignores case, dots and spaces. An unlisted name matches when it starts exactly one
/// book's name and has 3 or more letters; when it starts several, the error names them.
/// </summary>
public sealed class BookNames
{
    // Index = book number - 1. The first name is the English name; further names are full alternatives (also used
    // for prefixes); abbreviations only match exactly.
    private static readonly (string[] Names, string[] Abbreviations)[] Table =
    [
        (["Genesis"], ["Gen", "Ge", "Gn"]),
        (["Exodus"], ["Exod", "Exo", "Ex"]),
        (["Leviticus"], ["Lev", "Le", "Lv"]),
        (["Numbers"], ["Num", "Nu", "Nm", "Nb"]),
        (["Deuteronomy"], ["Deut", "Deu", "Dt"]),
        (["Joshua"], ["Josh", "Jos", "Jsh"]),
        (["Judges"], ["Judg", "Jdg", "Jg", "Jdgs"]),
        (["Ruth"], ["Rth", "Ru"]),
        (["1 Samuel"], ["1 Sam", "1 Sa", "1 Sm", "1 S"]),
        (["2 Samuel"], ["2 Sam", "2 Sa", "2 Sm", "2 S"]),
        (["1 Kings"], ["1 Kgs", "1 Ki", "1 Kin", "1 K"]),
        (["2 Kings"], ["2 Kgs", "2 Ki", "2 Kin", "2 K"]),
        (["1 Chronicles"], ["1 Chr", "1 Ch", "1 Chron"]),
        (["2 Chronicles"], ["2 Chr", "2 Ch", "2 Chron"]),
        (["Ezra"], ["Ezr"]),
        (["Nehemiah"], ["Neh", "Ne"]),
        (["Esther"], ["Esth", "Est", "Es"]),
        (["Job"], ["Jb"]),
        (["Psalms", "Psalm"], ["Ps", "Psa", "Psm", "Pss"]),
        (["Proverbs"], ["Prov", "Pro", "Prv", "Pr"]),
        (["Ecclesiastes"], ["Eccl", "Ecc", "Ec", "Qoh"]),
        (["Song of Solomon", "Song of Songs"], ["Song", "SoS", "So", "SS", "Cant"]),
        (["Isaiah"], ["Isa", "Is"]),
        (["Jeremiah"], ["Jer", "Je", "Jr"]),
        (["Lamentations"], ["Lam", "La"]),
        (["Ezekiel"], ["Ezek", "Eze", "Ezk"]),
        (["Daniel"], ["Dan", "Da", "Dn"]),
        (["Hosea"], ["Hos", "Ho"]),
        (["Joel"], ["Jl"]),
        (["Amos"], ["Am"]),
        (["Obadiah"], ["Obad", "Ob"]),
        (["Jonah"], ["Jnh", "Jon"]),
        (["Micah"], ["Mic", "Mc"]),
        (["Nahum"], ["Nah", "Na"]),
        (["Habakkuk"], ["Hab", "Hb"]),
        (["Zephaniah"], ["Zeph", "Zep", "Zp"]),
        (["Haggai"], ["Hag", "Hg"]),
        (["Zechariah"], ["Zech", "Zec", "Zc"]),
        (["Malachi"], ["Mal", "Ml"]),
        (["Matthew"], ["Matt", "Mat", "Mt"]),
        (["Mark"], ["Mrk", "Mar", "Mk", "Mr"]),
        (["Luke"], ["Luk", "Lk"]),
        (["John"], ["Jn", "Jhn", "Joh"]),
        (["Acts"], ["Act", "Ac"]),
        (["Romans"], ["Rom", "Ro", "Rm"]),
        (["1 Corinthians"], ["1 Cor", "1 Co"]),
        (["2 Corinthians"], ["2 Cor", "2 Co"]),
        (["Galatians"], ["Gal", "Ga"]),
        (["Ephesians"], ["Eph", "Ephes"]),
        (["Philippians"], ["Phil", "Php", "Pp"]),
        (["Colossians"], ["Col"]),
        (["1 Thessalonians"], ["1 Thess", "1 Thes", "1 Th"]),
        (["2 Thessalonians"], ["2 Thess", "2 Thes", "2 Th"]),
        (["1 Timothy"], ["1 Tim", "1 Ti", "1 Tm"]),
        (["2 Timothy"], ["2 Tim", "2 Ti", "2 Tm"]),
        (["Titus"], ["Tit", "Ti"]),
        (["Philemon"], ["Philem", "Phile", "Phlm", "Phm"]),
        (["Hebrews"], ["Heb"]),
        (["James"], ["Jas", "Jm"]),
        (["1 Peter"], ["1 Pet", "1 Pe", "1 Pt", "1 P"]),
        (["2 Peter"], ["2 Pet", "2 Pe", "2 Pt", "2 P"]),
        (["1 John"], ["1 Jn", "1 Jhn", "1 Jo", "1 Joh"]),
        (["2 John"], ["2 Jn", "2 Jhn", "2 Jo", "2 Joh"]),
        (["3 John"], ["3 Jn", "3 Jhn", "3 Jo", "3 Joh"]),
        (["Jude"], ["Jud", "Jd"]),
        (["Revelation", "Revelations"], ["Rev", "Re", "Rv"]),
    ];

    private readonly Dictionary<string, int> exact = new(StringComparer.Ordinal);
    private readonly List<(string Key, int Number)> fullNames = [];
    private readonly string[] displayNames = [.. Table.Select(b => b.Names[0])];

    /// <param name="bibleBooks">The Bible's own names; they win over the table where the two disagree.</param>
    public BookNames(IEnumerable<(int Number, string Name, string? ShortName)> bibleBooks)
    {
        ArgumentNullException.ThrowIfNull(bibleBooks);
        for (var i = 0; i < Table.Length; i++)
        {
            foreach (var name in Table[i].Names)
                AddName(name, i + 1);
            foreach (var abbreviation in Table[i].Abbreviations)
                exact[Normalize(abbreviation)] = i + 1;
        }
        foreach (var (number, name, shortName) in bibleBooks)
        {
            if (number is < 1 or > ZefaniaReader.BookCount)
                continue;
            AddName(name, number);
            displayNames[number - 1] = name;
            if (!string.IsNullOrWhiteSpace(shortName))
                exact[Normalize(shortName)] = number;
        }
    }

    /// <summary>The English table alone.</summary>
    public static BookNames English { get; } = new([]);

    /// <summary>Our English name for book <paramref name="number"/> (1-66).</summary>
    public static string EnglishName(int number) => Table[number - 1].Names[0];

    /// <summary>Every name and abbreviation in the English table for book <paramref name="number"/>, for tests.</summary>
    public static IReadOnlyList<string> TableEntries(int number) => [.. Table[number - 1].Names, .. Table[number - 1].Abbreviations];

    public BookMatch Find(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        var shown = typed.Trim();
        var key = Normalize(typed);
        var roman = RomanToDigit(key);

        if (exact.TryGetValue(key, out var number) || (roman is not null && exact.TryGetValue(roman, out number)))
            return new BookMatch(number, null);

        var books = StartingWith(key);
        if (books.Count == 0 && roman is not null)
        {
            key = roman;
            books = StartingWith(key);
        }
        if (books.Count == 1 && key.Count(char.IsLetter) >= 3)
            return new BookMatch(books[0], null);
        if (books.Count > 1)
            return new BookMatch(null, $"'{shown}' could be {JoinOr(books.Select(n => displayNames[n - 1]))}.");
        return new BookMatch(null, $"No book called '{shown}'.");
    }

    private void AddName(string name, int number)
    {
        var key = Normalize(name);
        if (key.Length == 0)
            return;
        exact[key] = number;
        fullNames.Add((key, number));
    }

    private List<int> StartingWith(string key) =>
        key.Length == 0
            ? []
            : [.. fullNames.Where(n => n.Key.StartsWith(key, StringComparison.Ordinal)).Select(n => n.Number).Distinct().Order()];

    /// <summary>Lower case, letters and digits only: "1 Cor." and "1cor" are the same key.</summary>
    internal static string Normalize(string name)
    {
        var key = new StringBuilder(name.Length);
        foreach (var c in name)
        {
            if (char.IsLetterOrDigit(c))
                key.Append(char.ToLower(c, CultureInfo.InvariantCulture));
        }
        return key.ToString();
    }

    /// <summary>"iicor" → "2cor": a leading I, II or III followed by a letter; null when there is none.</summary>
    private static string? RomanToDigit(string key)
    {
        foreach (var (roman, digit) in new[] { ("iii", '3'), ("ii", '2'), ("i", '1') })
        {
            if (key.Length > roman.Length && key.StartsWith(roman, StringComparison.Ordinal) && char.IsLetter(key[roman.Length]))
                return digit + key[roman.Length..];
        }
        return null;
    }

    private static string JoinOr(IEnumerable<string> names)
    {
        var list = names.ToList();
        return list.Count == 1 ? list[0] : string.Join(", ", list.Take(list.Count - 1)) + " or " + list[^1];
    }
}
