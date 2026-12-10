using System.Collections.Immutable;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Storage;

/// <summary>
/// The safety net before a save: the model has no compile-time "required", so an object built in code can have an empty Id
/// or a blank name. Each method returns a readable list of problems, empty when the object may be saved.
/// </summary>
public static class SaveValidation
{
    public static IReadOnlyList<string> Validate(Show show)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(show.Title)) problems.Add("Show: the title is empty.");
        CheckShowIds(show, "Show", problems);
        CheckShowActions(show, "Show", problems);
        CheckShowPictures(show, "Show", problems);
        return problems;
    }

    public static IReadOnlyList<string> Validate(Service service)
    {
        var problems = new List<string>();
        if (service.Id.IsEmpty) problems.Add("Service: the Id is empty.");
        if (string.IsNullOrWhiteSpace(service.Name)) problems.Add("Service: the name is empty.");
        CheckItems(service.Items, problems);
        CheckActions(service.Actions, ActionLevel.Service, "Service", problems);
        CheckNameSet(service.Variables.Select(v => v.Name), "Variable", problems);
        return problems;
    }

    public static IReadOnlyList<string> Validate(ServiceTemplate template)
    {
        var problems = new List<string>();
        if (template.Id.IsEmpty) problems.Add("Service Template: the Id is empty.");
        if (string.IsNullOrWhiteSpace(template.Name)) problems.Add("Service Template: the name is empty.");
        CheckItems(template.Items, problems);
        CheckActions(template.Actions, ActionLevel.ServiceTemplate, "Service Template", problems);
        CheckNameSet(template.Variables.Select(v => v.Name), "Variable", problems);
        return problems;
    }

    public static IReadOnlyList<string> Validate(Template template)
    {
        var problems = new List<string>();
        if (template.Id.IsEmpty) problems.Add("Template: the Id is empty.");
        if (string.IsNullOrWhiteSpace(template.Name)) problems.Add("Template: the name is empty.");
        CheckBoxes(template.Boxes, problems);
        CheckPictures(template.PictureBoxes, "Template", problems);
        return problems;
    }

    /// <summary>
    /// TPL-001, C3.1 decision 7: the editor can't produce these, so this guards hand-edited files. Names are required and
    /// unique ignoring case (TPL-014), one copyright box at most, every box inside the canvas with a size.
    /// </summary>
    private static void CheckBoxes(ImmutableArray<TemplateBox> boxes, List<string> problems)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var box in boxes)
        {
            var name = box.Name.Trim();
            if (name.Length == 0) problems.Add("Template: a box has no name.");
            else if (!seen.Add(name)) problems.Add($"Template box \"{name}\": the name is used more than once.");

            if (!InsideCanvas(box.Geometry))
                problems.Add($"Template box \"{name}\": it must have a size and lie inside the canvas.");
        }

        if (boxes.Count(b => b.IsCopyrightBox) > 1) problems.Add("Template: only one box can be the copyright box.");
    }

    /// <summary>SLD-030, SLD-033: as Template Boxes, a picture has a size and lies inside the canvas; it also needs its file.</summary>
    private static void CheckPictures(ImmutableArray<SlidePictureBox> pictures, string where, List<string> problems)
    {
        for (var i = 0; i < pictures.Length; i++)
        {
            if (pictures[i].MediaPath.Value is null) problems.Add($"{where}, picture {i + 1}: it has no image file.");
            if (!InsideCanvas(pictures[i].Geometry)) problems.Add($"{where}, picture {i + 1}: it must have a size and lie inside the canvas.");
        }
    }

    private static void CheckShowPictures(Show show, string where, List<string> problems)
    {
        for (var i = 0; i < show.Slides.Length; i++)
            CheckPictures(show.Slides[i].PictureBoxes, $"{where}, slide {i + 1}", problems);
    }

    private static bool InsideCanvas(RectRelative? g)
    {
        const double Slack = 1e-9; // fractions saved as decimals may land a hair past 1
        return g is not null && g.Width > 0 && g.Height > 0 && g.X >= 0 && g.Y >= 0 && g.X + g.Width <= 1 + Slack && g.Y + g.Height <= 1 + Slack;
    }

    public static IReadOnlyList<string> Validate(CategoryList list)
    {
        var problems = new List<string>();
        for (var i = 0; i < list.Categories.Length; i++)
        {
            if (list.Categories[i].Id.IsEmpty) problems.Add($"Category {i + 1}: the Id is empty.");
            if (string.IsNullOrWhiteSpace(list.Categories[i].Name)) problems.Add($"Category {i + 1}: the name is empty.");
        }
        if (!BuiltInCategories.IsPresentIn(list)) problems.Add("Categories: the built-in Scripture Category can't be removed.");
        return problems;
    }

    /// <summary>
    /// LIVE-030: the form can't produce a bad crossfade, so that only guards hand-edited files (C2.6 decision 13).
    /// VAR-009: Library Variable names follow VAR-001 and are unique ignoring case; only Text has choices.
    /// SLD-021d: standard font names are not blank and unique ignoring case.
    /// </summary>
    public static IReadOnlyList<string> Validate(LibrarySettings settings)
    {
        var problems = new List<string>();
        if (settings.CrossfadeMilliseconds is < MinCrossfadeMilliseconds or > MaxCrossfadeMilliseconds)
            problems.Add($"Library settings: the crossfade must be {MinCrossfadeMilliseconds} to {MaxCrossfadeMilliseconds} ms.");
        CheckNameSet(settings.Variables.Select(d => d.Name), "Variable", problems);
        CheckNameSet(settings.Timers.Select(t => t.Name), "Timer", problems); // TMR-001
        foreach (var definition in settings.Variables.Where(d => d.Kind != VariableKind.Text && !d.Choices.IsDefaultOrEmpty))
            problems.Add($"Variable \"{definition.Name}\": only Text Variables can have choices.");
        var fonts = new HashSet<string>(FontNames.Comparer);
        foreach (var font in settings.StandardFonts)
        {
            if (string.IsNullOrWhiteSpace(font)) problems.Add("Standard fonts: a font has no name.");
            else if (!fonts.Add(font)) problems.Add($"Standard font \"{font}\": it is listed more than once.");
        }
        return problems;
    }

    public const int MinCrossfadeMilliseconds = 100;
    public const int MaxCrossfadeMilliseconds = 1000;

    /// <summary>SCR-004: a display name and an abbreviation of at most <see cref="Bible.MaxAbbreviationLength"/> characters.</summary>
    public static IReadOnlyList<string> Validate(Bible bible)
    {
        var problems = new List<string>();
        if (bible.Id.IsEmpty) problems.Add("Bible: the Id is empty.");
        if (string.IsNullOrWhiteSpace(bible.Name)) problems.Add("Bible: the name is empty.");
        if (string.IsNullOrWhiteSpace(bible.Abbreviation)) problems.Add("Bible: the abbreviation is empty.");
        else if (bible.Abbreviation.Length > Bible.MaxAbbreviationLength)
            problems.Add($"Bible: the abbreviation can be at most {Bible.MaxAbbreviationLength} characters.");
        return problems;
    }

    public static IReadOnlyList<string> Validate(ServiceState state) =>
        state.ServiceId.IsEmpty ? ["Service state: the Service Id is empty."] : [];

    public static IReadOnlyList<string> Validate(ServiceUsageLog log)
    {
        var problems = new List<string>();
        if (log.ServiceId.IsEmpty) problems.Add("CCLI log: the Service Id is empty.");
        foreach (var entry in log.Entries.Where(e => e.Reportable && string.IsNullOrWhiteSpace(e.CcliSongNumber)))
            problems.Add($"CCLI log: \"{entry.Title}\" is reportable but has no CCLI number.");
        return problems;
    }

    /// <summary>VAR-001, TMR-001: valid characters, and no two names of a kind the same, ignoring case.</summary>
    private static void CheckNameSet(IEnumerable<string> names, string kind, List<string> problems)
    {
        var seen = new HashSet<string>(VariableNames.Comparer);
        foreach (var name in names)
        {
            if (!VariableNames.IsValid(name)) problems.Add($"{kind} \"{name}\": names can only use letters, digits and underscores.");
            else if (!seen.Add(name)) problems.Add($"{kind} \"{name}\": the name is used more than once.");
        }
    }

    /// <summary>ACT-010..016: an Action's trigger must be one that is allowed where the Action lives.</summary>
    private static void CheckActions(ImmutableArray<TriggeredAction> actions, ActionLevel level, string where, List<string> problems)
    {
        for (var i = 0; i < actions.Length; i++)
            if (!ActionRules.IsAllowed(actions[i].Trigger, level))
                problems.Add($"{where}: Action {i + 1} uses the trigger {actions[i].Trigger.GetType().Name}, which isn't allowed here.");
    }

    private static void CheckShowActions(Show show, string where, List<string> problems)
    {
        CheckActions(show.Actions, ActionLevel.Show, where, problems);
        for (var i = 0; i < show.Slides.Length; i++)
            CheckActions(show.Slides[i].Actions, ActionLevel.Slide, $"{where}, slide {i + 1}", problems);
    }

    /// <summary>Ids only. A nested Show (a Service-local copy, generated Scripture) takes its title from elsewhere, so a blank one isn't an error here.</summary>
    private static void CheckShowIds(Show show, string where, List<string> problems)
    {
        if (show.Id.IsEmpty) problems.Add($"{where}: the Id is empty.");
        for (var i = 0; i < show.Slides.Length; i++)
        {
            var slide = show.Slides[i];
            if (slide.Id.IsEmpty) problems.Add($"{where}: slide {i + 1} has an empty Id.");
            for (var b = 0; b < slide.TextBoxes.Length; b++)
                if (slide.TextBoxes[b].Id.IsEmpty)
                    problems.Add($"{where}: slide {i + 1}, text box {b + 1} has an empty Id.");
        }
    }

    private static void CheckItems(IReadOnlyList<ServiceItem> items, List<string> problems)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var where = item is PlaceholderItem ? $"Placeholder {i + 1}" : $"Show {i + 1}";
            if (item.Id.IsEmpty) problems.Add($"{where}: the Id is empty.");
            CheckActions(item.Actions, ActionLevel.ServiceItem, where, problems);

            switch (item)
            {
                case ShowCopyItem { LocalShow: null }:
                    problems.Add($"{where}: the local Show is missing.");
                    break;
                case ShowCopyItem copy:
                    CheckShowIds(copy.LocalShow, $"{where} (local Show)", problems);
                    CheckShowActions(copy.LocalShow, $"{where} (local Show)", problems);
                    CheckShowPictures(copy.LocalShow, $"{where} (local Show)", problems);
                    break;
                case ScriptureItem { Generated: { } generated }:
                    CheckShowIds(generated, $"{where} (generated Show)", problems);
                    CheckShowActions(generated, $"{where} (generated Show)", problems);
                    break;
            }
        }
    }
}
