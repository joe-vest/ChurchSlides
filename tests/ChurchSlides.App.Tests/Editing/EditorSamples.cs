using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using Inline = ChurchSlides.Domain.Text.Inline;
using Paragraph = ChurchSlides.Domain.Text.Paragraph;

namespace ChurchSlides.App.Tests.Editing;

public sealed record EditorSample(string Name, RichText Text, TextDefaults Defaults)
{
    public override string ToString() => Name;
}

/// <summary>
/// The nine S3 sample shapes from the spike (C0.3) and seeded random documents, with made-up wording: the tests
/// only care about formatting, tokens and paragraph structure.
/// </summary>
public static class EditorSamples
{
    public const double CanvasHeight = 1080;

    private static readonly TextDefaults Body = new() { FontFamily = "Segoe UI", FontSizeRelative = 0.065, ColorHex = "#FFFFFF" };

    public static readonly SlideTextBox PlainBox = new() { Id = Domain.Id<SlideTextBox>.New(), TemplateBoxName = "body" };

    public static readonly IReadOnlyList<EditorSample> All =
    [
        Sample("Verse, one bold word", Body,
            P(T("Morning light upon the "), T("quiet", new RunFormat { Bold = true }), T(" hills")),
            P(T("Calls the waking fields to sing")),
            P(T("Every valley, every stream")),
            P(T("Answers with a gentle ring"))),

        Sample("Mixed fonts and sizes in a line", Body with { HAlign = HorizontalAlign.Left },
            P(T("Lift "), T("high", new RunFormat { FontFamily = "Georgia", FontSize = 0.09 }), T(" the "),
              T("lantern", new RunFormat { FontFamily = "Times New Roman", FontSize = 0.05, Italic = true }),
              T(", bright along the "), T("road", new RunFormat { FontFamily = "Consolas", FontSize = 0.075, Bold = true })),
            P(T("Carry it through the evening, share the load."))),

        Sample("Colored range across a paragraph break", Body with { LineSpacing = 1.2 },
            P(T("Where the river bends its way "), T("past the willow tree,", new RunFormat { ColorHex = "#FFD54F" })),
            P(T("Rest a while beside the shore", new RunFormat { ColorHex = "#FFD54F" }), T(" and see;")),
            P(T("Patient waters, steady, slow, keep their company."))),

        Sample("Italic chorus, explicit and default runs", Body with { Italic = true, VAlign = VerticalAlign.Bottom },
            P(T("Sing it out "), T("(explicit italic)", new RunFormat { Italic = true }), T(" across the land,")),
            P(T("Sing it out, "), T("sing it out", new RunFormat { Italic = false, Bold = true }), T(" hand in hand."))),

        Sample("Long text that overflows", Body with { FontSizeRelative = 0.075, VAlign = VerticalAlign.Top },
            [.. Enumerable.Range(1, 12).Select(n => P(T($"Line {n} of a long made-up verse that keeps on going past the box")))]),

        Sample("Each token kind, formatted (VAR-006)", Body with { FontSizeRelative = 0.055 },
            P(T("Preacher: "), Tok("{{preacher}}", new RunFormat { Bold = true, ColorHex = "#90CAF9" })),
            P(T("Today: "), Tok("{{sermonTitle}}", new RunFormat { Italic = true })),
            P(Tok("{{show.title}}", new RunFormat { FontFamily = "Georgia" }), T(" by "), Tok("{{show.authors}}")),
            P(Tok("{{show.copyright}}", new RunFormat { FontSize = 0.035 }), T(" · CCLI song "), Tok("{{show.ccli}}")),
            P(Tok("{{church.ccliLicense}}", new RunFormat { FontSize = 0.035, ColorHex = "#B0BEC5" }))),

        Sample("Timer token alone (TMR-009)", Body with { FontSizeRelative = 0.18, Bold = true },
            P(Tok("{{timer:ServiceStart}}"))),

        Sample("Timer token next to text (TMR-009 problem)", Body,
            P(T("Service starts in "), Tok("{{timer:ServiceStart}}", new RunFormat { Bold = true }))),

        Sample("Font that isn't installed (fallback)", Body with { FontFamily = "Hymnal Sans Not Installed" },
            P(T("Bright the stars above the plain")),
            P(T("Softly comes "), T("the evening", new RunFormat { FontFamily = "Another Missing Font", Bold = true }), T(" rain."))),
    ];

    /// <summary>
    /// The sample Library's "Sermon outline" (C3.1L decision 12) plus a deeper level, a plain indented note and a plain
    /// line, so every list shape the editor builds is in one document.
    /// </summary>
    public static readonly RichText OutlineSample = new()
    {
        Paragraphs =
        [
            L(ListKind.Number, 1, T("Rejoice in the Lord "), T("always", new RunFormat { Underline = true })),
            L(ListKind.Bullet, 2, T("not only when things go well")),
            L(ListKind.Bullet, 2, T("the Lord is near")),
            L(ListKind.Number, 1, T("Do not be anxious about anything, but in every situation, by prayer and petition, present your requests")),
            L(ListKind.Number, 2, T("pray about everything")),
            L(ListKind.Number, 3, T("with thanksgiving")),
            Indented(2, T("a note under the point")),
            L(ListKind.Number, 1, T("The peace of God will guard your hearts")),
            P(T("Amen")),
        ],
    };

    private static readonly string[] Words =
        ["light", "river", "morning", "song", "field", "stone", "quiet", "bright", "  ", "!", ",", "é", "ü", "–", "'"];

    private static readonly string[] Families = ["Segoe UI", "Georgia", "Arial", "Times New Roman", "Consolas"];
    private static readonly double[] Sizes = [0.04, 0.05, 0.065, 0.08, 0.1];
    private static readonly string[] Colors = ["#FFFFFF", "#FFD54F", "#90CAF9", "#EF9A9A", "#000000"];
    private static readonly string[] Tokens = ["{{preacher}}", "{{timer:Countdown}}", "{{show.title}}", "{{show.ccli}}", "{{church.ccliLicense}}"];

    /// <summary>A random document in normal form, so a lossless round trip gives it back unchanged (S3-a).</summary>
    public static RichText RandomDocument(int seed)
    {
        var random = new Random(seed);
        var paragraphs = new List<Paragraph>();
        var count = random.Next(1, 5);
        for (var p = 0; p < count; p++)
        {
            var inlines = new List<Inline>();
            for (var r = random.Next(count == 1 ? 1 : 0, 6); r > 0; r--)
            {
                var format = RandomFormat(random);
                if (random.NextDouble() < 0.15)
                    inlines.Add(Tok(Tokens[random.Next(Tokens.Length)], format));
                else
                    inlines.Add(T(string.Join(" ", Enumerable.Range(0, random.Next(1, 5)).Select(_ => Words[random.Next(Words.Length)])), format));
            }
            paragraphs.Add(new Paragraph { Inlines = [.. inlines] });
        }
        return RichTextEdit.Normalize(new RichText { Paragraphs = [.. paragraphs] });
    }

    /// <summary>Made-up lines of hymn length, for the line-break agreement (S3-b).</summary>
    private static readonly string[] LyricLines =
    [
        "Morning light upon the quiet hills",
        "Calls the waking fields to sing",
        "Every valley, every stream and every tree",
        "Answers with a gentle ring of praise",
        "Where the river bends its way past the willow",
        "Rest a while beside the shore and see",
        "Patient waters, steady, slow, keep their company",
        "Lift high the lantern, bright along the road",
        "Carry it through the evening, share the load",
        "Sing it out across the land, hand in hand",
        "When the night is long and the wind is cold",
        "Hold the promise that the old ones told",
        "Bright the stars above the plain tonight",
        "Softly comes the evening rain upon the roof",
        "Gather in, the table's set, the door is wide",
        "No one waits alone outside, come in, come in",
    ];

    /// <summary>A few lyric lines with some words formatted at random (fonts, sizes, bold, italic), in normal form.</summary>
    public static RichText RandomLyric(int seed)
    {
        var random = new Random(seed);
        var paragraphs = new List<Paragraph>();
        for (var p = random.Next(2, 6); p > 0; p--)
        {
            var words = LyricLines[random.Next(LyricLines.Length)].Split(' ');
            var inlines = new List<Inline>();
            for (var w = 0; w < words.Length; w++)
            {
                var format = random.NextDouble() < 0.75 ? null : RandomFormat(random);
                inlines.Add(T(words[w], format));
                if (w < words.Length - 1) inlines.Add(T(" ", format));
            }
            paragraphs.Add(new Paragraph { Inlines = [.. inlines] });
        }
        return RichTextEdit.Normalize(new RichText { Paragraphs = [.. paragraphs] });
    }

    private static RunFormat? RandomFormat(Random random)
    {
        if (random.NextDouble() < 0.4) return null;
        var f = new RunFormat
        {
            FontFamily = random.NextDouble() < 0.3 ? Families[random.Next(Families.Length)] : null,
            FontSize = random.NextDouble() < 0.3 ? Sizes[random.Next(Sizes.Length)] : null,
            ColorHex = random.NextDouble() < 0.3 ? Colors[random.Next(Colors.Length)] : null,
            Bold = random.NextDouble() < 0.3 ? random.NextDouble() < 0.7 : null,
            Italic = random.NextDouble() < 0.3 ? random.NextDouble() < 0.7 : null,
        };
        return f == RunFormat.None ? null : f;
    }

    private static EditorSample Sample(string name, TextDefaults defaults, params Paragraph[] paragraphs) =>
        new(name, new RichText { Paragraphs = [.. paragraphs] }, defaults);

    public static Paragraph P(params Inline[] inlines) => new() { Inlines = [.. inlines] };

    /// <summary>A list paragraph (SLD-024).</summary>
    public static Paragraph L(ListKind kind, int indent, params Inline[] inlines) => new() { Inlines = [.. inlines], List = kind, Indent = indent };

    /// <summary>An indented paragraph without a marker.</summary>
    public static Paragraph Indented(int indent, params Inline[] inlines) => new() { Inlines = [.. inlines], Indent = indent };

    public static TextRun T(string text, RunFormat? format = null) => new() { Text = text, Format = format };

    public static TokenRun Tok(string markup, RunFormat? format = null) =>
        TokenMarkup.Parse(markup) is [TokenRun token] ? token with { Format = format } : throw new ArgumentException($"Not a token: {markup}");
}
