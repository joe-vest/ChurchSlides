using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Engine.Check;

/// <summary>
/// Variables used but empty or undefined (VAR-005): one warning per name however many slides use it, pointing at the
/// first (C6.2 decision 3). The target is the name in lower case, since names match ignoring case.
/// </summary>
internal sealed class VariableRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        var found = new Dictionary<string, (CheckedSlide First, bool Undefined, int Slides)>(VariableNames.Comparer);
        foreach (var slide in context.Slides)
        {
            var names = slide.Model.Problems
                .Select(p => p switch { VariableEmpty e => (e.Name, false), VariableUndefined u => (u.Name, true), _ => default })
                .Where(x => x.Name is not null)
                .DistinctBy(x => x.Name, VariableNames.Comparer);
            foreach (var (name, undefined) in names)
                found[name] = found.TryGetValue(name, out var seen) ? seen with { Slides = seen.Slides + 1 } : (slide, undefined, 1);
        }

        return found.Select(x =>
        {
            var what = x.Value.Undefined ? "isn't defined in this Service" : "is empty";
            var where = x.Value.Slides == 1 ? context.SlideName(x.Value.First) : $"{x.Value.Slides} slides, first {context.SlideName(x.Value.First)}";
            return new CheckWarning(CheckRules.Variable, x.Key.ToLowerInvariant(), $"Variable {x.Key} {what} (used on {where}).",
                x.Value.First.Ref.ItemId, x.Value.First.Ref.SlideId);
        });
    }
}

/// <summary>
/// Fonts drawn on the displayable slides that aren't installed on this computer (SLD-021d, C10.9 decision 8): text and Timer
/// runs, the copyright box and list markers, as resolved. One warning per font, ignoring case, pointing at the first slide;
/// the target is the name in lower case. Runs just before <see cref="OverflowRule"/>, so the cause reads before the overflow.
/// </summary>
internal sealed class MissingFontRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        var found = new Dictionary<string, (string Name, CheckedSlide First, int Slides)>(FontNames.Comparer);
        foreach (var slide in context.Slides)
        {
            var missing = DrawnFonts(slide.Model)
                .Distinct(FontNames.Comparer)
                .Where(font => !context.Input.FontInstalled(font));
            foreach (var font in missing)
                found[font] = found.TryGetValue(font, out var seen) ? seen with { Slides = seen.Slides + 1 } : (font, slide, 1);
        }

        return found.Values.Select(x =>
        {
            var where = x.Slides == 1 ? context.SlideName(x.First) : $"{x.Slides} slides, first {context.SlideName(x.First)}";
            return new CheckWarning(CheckRules.MissingFont, x.Name.ToLowerInvariant(),
                $"Font {x.Name} isn't installed on this computer, so its text will look different here and may not fit (used on {where}).",
                x.First.Ref.ItemId, x.First.Ref.SlideId);
        });
    }

    /// <summary>Only what is drawn: an empty run or box draws nothing, and a marker only on a list paragraph.</summary>
    private static IEnumerable<string> DrawnFonts(RenderModel model)
    {
        foreach (var box in model.TextBoxes)
        {
            foreach (var paragraph in box.Paragraphs)
            {
                if (paragraph.Marker is not null && (box.MarkerStyle ?? paragraph.Runs.FirstOrDefault()?.Style) is { } marker)
                    yield return marker.FontFamily;
                foreach (var run in paragraph.Runs.Where(r => r is RenderTimerRun or RenderTextRun { Text.Length: > 0 }))
                    yield return run.Style.FontFamily;
            }
        }
    }
}

/// <summary>Text that doesn't fit its box, measured by the App (SLD-028). One warning per box.</summary>
internal sealed class OverflowRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Slides.SelectMany(slide => slide.Overflowing.Distinct().Select(box => new CheckWarning(
            CheckRules.Overflow,
            SlideRuleKeys.Box(slide, box),
            box is null ? $"{context.SlideName(slide)}: the copyright notice doesn't fit its box." : $"{context.SlideName(slide)}: text doesn't fit its box.",
            slide.Ref.ItemId, slide.Ref.SlideId)));
}

/// <summary>
/// Template problems resolution worked around (TPL-014, TPL-027): a Text Box whose Template Box isn't there (one per
/// box), a Template that no longer exists (one per Template) and no Template at all (one).
/// </summary>
internal sealed class TemplateRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Slides.SelectMany(slide => slide.Model.Problems.Select(problem => problem switch
        {
            TemplateBoxNotFound b => new CheckWarning(CheckRules.Template, SlideRuleKeys.Box(slide, b.TextBoxId),
                $"{context.SlideName(slide)}: the Template has no box named {b.BoxName}, so its text is in the first box.",
                slide.Ref.ItemId, slide.Ref.SlideId),
            TemplateMissing m => new CheckWarning(CheckRules.Template, m.TemplateId.ToString(),
                $"{context.SlideName(slide)}: a Template it uses no longer exists.", slide.Ref.ItemId, slide.Ref.SlideId),
            NoTemplateAvailable => new CheckWarning(CheckRules.Template, "none",
                $"{context.SlideName(slide)}: no Template is set, so the plain one is used.", slide.Ref.ItemId, slide.Ref.SlideId),
            _ => null,
        }).OfType<CheckWarning>());
}

/// <summary>
/// Timer tokens (TMR-009): naming an undefined Timer (one per name, target the name) or not alone in their Text Box
/// (one per box).
/// </summary>
internal sealed class TimerTokenRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Slides.SelectMany(slide => slide.Model.Problems.Select(problem => problem switch
        {
            TimerUndefined u => new CheckWarning(CheckRules.TimerToken, u.Name.ToLowerInvariant(),
                $"{context.SlideName(slide)}: Timer {u.Name} isn't defined.", slide.Ref.ItemId, slide.Ref.SlideId),
            TimerTokenNotAlone a => new CheckWarning(CheckRules.TimerToken, SlideRuleKeys.Box(slide, a.TextBoxId),
                $"{context.SlideName(slide)}: Timer {a.TimerName} must be alone in its Text Box.", slide.Ref.ItemId, slide.Ref.SlideId),
            _ => null,
        }).OfType<CheckWarning>());
}

/// <summary>
/// Missing media files (LIB-011, SLD-031): backgrounds and Picture Boxes of the displayable slides (Template's and the
/// slide's own, as resolved), the logo and Show audio. One warning per file, pointing at its first use; the target is
/// the path.
/// </summary>
internal sealed class MissingMediaRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context)
    {
        var exists = context.Input.MediaExists;
        if (context.Input.Settings.LogoPath is { } logo && !exists(logo))
            yield return new(CheckRules.MissingMedia, Key(logo), $"The logo {logo} is missing.");

        for (var n = 0; n < context.Sequence.Items.Length; n++)
        {
            if (context.Sequence.Items[n].Show?.Audio is { } audio && !exists(audio.MediaPath))
            {
                yield return new(CheckRules.MissingMedia, Key(audio.MediaPath),
                    $"{context.ItemName(n)}: the audio file {audio.MediaPath} is missing.", context.Sequence.Items[n].ItemId);
            }
        }

        foreach (var slide in context.Slides)
        {
            var images = slide.Model.Pictures.Select(p => p.MediaPath);
            if (slide.Model.Background is { Kind: MediaKind.Image, MediaPath: { } background }) images = images.Prepend(background);
            foreach (var path in images.Where(p => !exists(p)))
            {
                yield return new(CheckRules.MissingMedia, Key(path),
                    $"{context.SlideName(slide)}: the image {path} is missing.", slide.Ref.ItemId, slide.Ref.SlideId);
            }
        }
    }

    /// <summary>Library paths match ignoring case, as on Windows.</summary>
    private static string Key(LibraryRelativePath path) => path.Value.ToLowerInvariant();
}

internal static class SlideRuleKeys
{
    /// <summary>"item/slide/box", or "item/slide/copyright" for the generated copyright box.</summary>
    public static string Box(CheckedSlide slide, Id<SlideTextBox>? box) =>
        $"{slide.Ref.ItemId}/{slide.Ref.SlideId}/{(box is { } id ? id.ToString() : "copyright")}";
}
