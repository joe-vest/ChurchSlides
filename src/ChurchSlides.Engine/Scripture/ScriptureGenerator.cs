using System.Collections.Immutable;
using System.Globalization;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Scripture.References;
using ChurchSlides.Scripture.Text;

namespace ChurchSlides.Engine.Scripture;

/// <summary>
/// What slides are made against: the Library's Templates and settings, and the App's text measure (the same as SLD-028),
/// which gives the Text Boxes of a resolved slide whose text doesn't fit (ARCH 9.3).
/// </summary>
public sealed record SlideFit(TemplateSet Templates, LibrarySettings Settings, Func<RenderModel, IEnumerable<Id<SlideTextBox>?>> Overflowing);

/// <summary>The generated Show, and whether a reference line was asked for but the Template has no box for it.</summary>
public sealed record GeneratedSlides(Show Show, bool NoReferenceBox);

/// <summary>
/// Makes a Scripture Item's slides (SCR-008, SCR-009, SCR-010, SCR-017..020; C7.2 decisions 3 to 8). Per semicolon
/// segment: a verse too long for a slide alone is cut into pieces at a sentence end, else at <c>; : ,</c>, else at a
/// word; greedy packing gives the slide count; then, among splits into that many slides that all fit, the one whose
/// longest slide is shortest is chosen.
/// </summary>
public static class ScriptureGenerator
{
    /// <summary>The name of the box that takes the reference line, case ignored (SCR-010).</summary>
    public const string ReferenceBoxName = "reference";

    /// <summary>A verse number's size relative to the verse text (C7.2 decision 6).</summary>
    public const double NumberScale = 0.6;

    /// <summary>A Scripture Item's slides as a whole Show in the Scripture Category, titled with the reference.</summary>
    public static GeneratedSlides Generate(ScriptureSpec spec, Bible bible, BibleCache cache, Passage passage, SlideFit fit)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(passage);

        var show = new Show
        {
            Id = Id<Show>.New(),
            Title = ReferenceText.For(passage, cache.Index),
            Kind = ShowKind.Presentation,
            CategoryId = BuiltInCategories.ScriptureId,
            CopyrightPlacement = CopyrightPlacement.None,
            DefaultTemplateId = spec.TemplateId,
        };
        var made = Slides(spec, bible, cache, passage, fit, show, null);
        return new GeneratedSlides(show with { Slides = made.Slides }, made.NoReferenceBox);
    }

    /// <summary>
    /// The slides for <paramref name="passage"/> as they would sit in <paramref name="host"/>, each with
    /// <paramref name="slideTemplate"/> as its override, fitted to the Template that gives (C7.3 decision 1). The flag
    /// says a reference line was asked for but that Template has no box for it.
    /// </summary>
    public static (ImmutableArray<Slide> Slides, bool NoReferenceBox) Slides(
        ScriptureSpec spec, Bible bible, BibleCache cache, Passage passage, SlideFit fit, Show host, Id<Template>? slideTemplate)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(bible);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(passage);
        ArgumentNullException.ThrowIfNull(fit);
        ArgumentNullException.ThrowIfNull(host);

        var template = TemplateResolver.Resolve(new Slide { TemplateOverrideId = slideTemplate }, host, fit.Templates).Template;
        var maker = new SlideMaker(spec, bible, cache.Index, template, slideTemplate, host, fit);

        var texts = cache.ReadVerses(passage).ToDictionary(v => v.Key, v => ScriptureText.ForSlide(v.Text));
        var slides = passage.Segments.SelectMany(segment => maker.Segment([.. segment.Select(key => new Unit(key, texts[key]))]));
        return ([.. slides], spec.ShowReferenceLine && !HasReferenceBox(template));
    }

    /// <summary>Whether <paramref name="template"/> has a box named <c>reference</c> besides the verse box (SCR-010, C7.2 decision 5).</summary>
    public static bool HasReferenceBox(Template template) => ReferenceBoxOf(template) is not null;

    /// <summary>The first content box not named <c>reference</c>; the reference box itself if it is the only one.</summary>
    private static TemplateBox? VerseTemplateBox(Template template) => template.Boxes.FirstOrDefault(b =>
        !b.IsCopyrightBox && !string.Equals(b.Name, ReferenceBoxName, StringComparison.OrdinalIgnoreCase)) ?? TemplateBoxes.FirstContent(template);

    private static TemplateBox? ReferenceBoxOf(Template template) =>
        TemplateBoxes.Find(template, ReferenceBoxName) is { } box && box != VerseTemplateBox(template) ? box : null;

    /// <summary>A whole verse or a piece of one: what slides are packed from.</summary>
    private readonly record struct Unit(VerseKey Key, string Text);

    private sealed class SlideMaker(
        ScriptureSpec spec, Bible bible, BibleIndex index, Template template, Id<Template>? slideTemplate, Show host, SlideFit fit)
    {
        private readonly TemplateBox? verseBox = VerseTemplateBox(template);

        /// <summary>Null when the Template has no box named <c>reference</c> other than the verse box (C7.2 decision 5).</summary>
        private readonly TemplateBox? referenceBox = ReferenceBoxOf(template);

        /// <summary>The slides of one segment: pieces, greedy count, then the balanced split.</summary>
        public IEnumerable<Slide> Segment(IReadOnlyList<Unit> verses)
        {
            var units = verses.SelectMany(Pieces).ToList();
            var reach = Reach(units);
            var count = 0;
            for (var at = 0; at < units.Count; at = reach[at])
                count++;
            return Balance(units, reach, count).Select(range => Make(units[range]));
        }

        /// <summary>For each start, the end (exclusive) of the longest run from it that fits; at least one unit.</summary>
        private int[] Reach(List<Unit> units)
        {
            var reach = new int[units.Count];
            var end = 0;
            for (var start = 0; start < units.Count; start++)
            {
                end = Math.Max(end, start + 1);
                while (end < units.Count && Fits(units[start..(end + 1)]))
                    end++;
                reach[start] = end;
            }
            return reach;
        }

        /// <summary>
        /// The split into <paramref name="count"/> slides, each within its reach, whose longest slide in characters is
        /// shortest; ties keep earlier slides fuller (SCR-019).
        /// </summary>
        private static IEnumerable<Range> Balance(List<Unit> units, int[] reach, int count)
        {
            var n = units.Count;
            var chars = new int[n + 1];
            for (var i = 0; i < n; i++)
                chars[i + 1] = chars[i] + units[i].Text.Length;

            // best[k, i]: the smallest longest slide splitting units i.. into k slides; next[k, i]: where its first ends.
            var best = new int[count + 1, n + 1];
            var next = new int[count + 1, n + 1];
            for (var k = 0; k <= count; k++)
            {
                for (var i = 0; i <= n; i++)
                    best[k, i] = int.MaxValue;
            }
            best[0, n] = 0;
            for (var k = 1; k <= count; k++)
            {
                for (var i = n - 1; i >= 0; i--)
                {
                    for (var j = reach[i]; j > i; j--)
                    {
                        if (best[k - 1, j] == int.MaxValue)
                            continue;
                        var longest = Math.Max(chars[j] - chars[i], best[k - 1, j]);
                        if (longest < best[k, i])
                            (best[k, i], next[k, i]) = (longest, j);
                    }
                }
            }

            for (int k = count, i = 0; k > 0; i = next[k, i], k--)
                yield return i..next[k, i];
        }

        /// <summary>A verse as one unit, or cut into pieces when it doesn't fit a slide alone (SCR-018).</summary>
        private IEnumerable<Unit> Pieces(Unit verse)
        {
            var rest = verse.Text;
            while (!Fits([verse with { Text = rest }]))
            {
                var cut = LongestFittingCut(verse.Key, rest);
                yield return verse with { Text = rest[..cut].TrimEnd() };
                rest = rest[cut..].TrimStart();
                if (rest.Length == 0)
                    yield break;
            }
            yield return verse with { Text = rest };
        }

        /// <summary>
        /// Where to cut: after the longest prefix that fits ending at a sentence end, else at <c>; : ,</c>, else at a
        /// word; a first word that can't fit is cut after on its own (the overflow mark shows it).
        /// </summary>
        private int LongestFittingCut(VerseKey key, string text)
        {
            foreach (var marks in new[] { ".!?", ";:,", "" })
            {
                var cuts = Cuts(text, marks);
                int low = 0, high = cuts.Count - 1, found = -1;
                while (low <= high) // fitting is monotone in the prefix's length
                {
                    var middle = (low + high) / 2;
                    if (Fits([new Unit(key, text[..cuts[middle]].TrimEnd())]))
                        (found, low) = (middle, middle + 1);
                    else
                        high = middle - 1;
                }
                if (found >= 0)
                    return cuts[found];
            }
            var space = text.IndexOf(' ', StringComparison.Ordinal);
            return space > 0 ? space : text.Length;
        }

        /// <summary>
        /// Positions of the spaces that follow one of <paramref name="marks"/> (closing quotes and brackets allowed in
        /// between), or every space when <paramref name="marks"/> is empty.
        /// </summary>
        private static List<int> Cuts(string text, string marks)
        {
            var cuts = new List<int>();
            for (var i = 1; i < text.Length; i++)
            {
                if (text[i] != ' ')
                    continue;
                var before = i - 1;
                while (before > 0 && text[before] is '"' or '\'' or '’' or '”' or ')' or ']')
                    before--;
                if (marks.Length == 0 || marks.Contains(text[before], StringComparison.Ordinal))
                    cuts.Add(i);
            }
            return cuts;
        }

        private bool Fits(IReadOnlyList<Unit> units)
        {
            var slide = Make(units);
            var model = SlideResolver.Resolve(slide, new ResolutionContext
            {
                Templates = fit.Templates,
                Library = fit.Settings,
                Show = host with { Slides = [slide] },
                Position = new SlidePosition(true, true),
            });
            var verses = VerseBoxOf(slide)?.Id;
            return !fit.Overflowing(model).Contains(verses);
        }

        private SlideTextBox? VerseBoxOf(Slide slide) =>
            slide.TextBoxes.FirstOrDefault(b => verseBox is not null && b.TemplateBoxName == verseBox.Name);

        /// <summary>One slide: the verses as one paragraph in the verse box, its own reference line, labelled with it, with the override.</summary>
        private Slide Make(IReadOnlyList<Unit> units)
        {
            var reference = ReferenceText.For([.. units.Select(u => u.Key).Distinct()], index);
            var blank = SlideFactory.CreateBlank(template, reference);
            var boxes = blank.TextBoxes.Select(box =>
                box.TemplateBoxName == verseBox?.Name ? box with { Content = Verses(units) }
                : spec.ShowReferenceLine && box.TemplateBoxName == referenceBox?.Name ? box with { Content = Plain($"{reference} ({bible.Abbreviation})") }
                : box);
            return blank with { TextBoxes = [.. boxes], TemplateOverrideId = slideTemplate };
        }

        private RichText Verses(IReadOnlyList<Unit> units)
        {
            var numberFormat = new RunFormat { FontSize = NumberScale * (verseBox?.Defaults.FontSizeRelative ?? new TextDefaults().FontSizeRelative) };
            var inlines = ImmutableArray.CreateBuilder<Inline>();
            for (var i = 0; i < units.Count; i++)
            {
                var separator = i < units.Count - 1 ? " " : "";
                if (spec.ShowVerseNumbers)
                {
                    inlines.Add(new TextRun { Text = units[i].Key.Verse.ToString(CultureInfo.InvariantCulture), Format = numberFormat });
                    inlines.Add(new TextRun { Text = " " + units[i].Text + separator });
                }
                else
                {
                    inlines.Add(new TextRun { Text = units[i].Text + separator });
                }
            }
            return new RichText { Paragraphs = [new Paragraph { Inlines = inlines.ToImmutable() }] };
        }

        private static RichText Plain(string text) =>
            new() { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = text }] }] };
    }
}
