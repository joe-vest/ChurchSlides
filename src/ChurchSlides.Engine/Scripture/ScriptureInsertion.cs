using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Engine.Scripture;

/// <summary>The slides Insert Scripture made, or why it made none; <see cref="NoReferenceBox"/> as for a Scripture Item.</summary>
public sealed record ScriptureInsert(ImmutableArray<Slide> Slides, string? Error = null, bool NoReferenceBox = false);

/// <summary>
/// Insert Scripture in the Show Editor (SCR-022; C7.3 decisions 1 to 3): ordinary slides for any Show, made as a
/// Scripture Item's are, each with the Scripture Category's default Template as its override. One-time: nothing links
/// them back to the reference.
/// </summary>
public static class ScriptureInsertion
{
    /// <summary>The Scripture Category's default Template while it is in the Library; else null (decision 2).</summary>
    public static Id<Template>? Override(TemplateSet templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        return templates.Categories.TryGetValue(BuiltInCategories.ScriptureId, out var category)
            && category.DefaultTemplateId is { } id && templates.Templates.ContainsKey(id) ? id : null;
    }

    /// <summary>The Template the inserted slides will use in <paramref name="host"/>.</summary>
    public static Template TemplateFor(Show host, TemplateSet templates) =>
        TemplateResolver.Resolve(new Slide { TemplateOverrideId = Override(templates) }, host, templates).Template;

    /// <summary>
    /// The slides for <paramref name="spec"/>'s Bible, reference, verse numbers and reference line, fitted inside
    /// <paramref name="host"/>; its label and Template are not used. An error gives no slides.
    /// </summary>
    public static ScriptureInsert Make(Show host, ScriptureSpec spec, ScriptureSources sources)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(sources);

        var found = ScriptureItems.Look(spec, sources);
        if (found.Error is not null)
            return new([], found.Error);
        var made = ScriptureGenerator.Slides(spec, found.Bible!, found.Cache!, found.Passage!, sources.Fit, host, Override(sources.Fit.Templates));
        return new(made.Slides, null, made.NoReferenceBox);
    }
}
