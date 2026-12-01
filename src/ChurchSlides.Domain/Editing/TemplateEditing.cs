using System.Collections.Immutable;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Domain.Editing;

/// <summary>The outcome of a change to a Template. When refused, <see cref="Template"/> is the unchanged input.</summary>
public sealed record TemplateEditResult(Template Template, string? RefusedReason = null)
{
    public bool Succeeded => RefusedReason is null;
}

/// <summary>
/// Making and changing Templates (TPL-001, TPL-002, C3.1 decisions 7 and 9). Template names and box names are required
/// and unique ignoring case (box names match ignoring case, TPL-014). A Template always keeps one content box, so new
/// slides have somewhere to put text (TPL-026), and has at most one copyright box. Boxes stay inside the canvas.
/// </summary>
public static class TemplateEditing
{
    public const string DefaultName = "New Template";
    public const string EmptyNameReason = "Type a name for the Template.";
    public const string EmptyBoxNameReason = "Type a name for the box.";
    public const string UnknownBoxReason = "That box isn't in the Template.";
    public const string LastContentBoxReason = "A Template needs at least one box for slide text.";

    /// <summary>The smallest box width or height, as a fraction of the canvas.</summary>
    public const double MinBoxSize = 0.02;

    public static string DuplicateNameReason(string name) => $"There is already a Template called \"{name}\".";

    public static string DuplicateBoxReason(string name) => $"There is already a box called \"{name}\".";

    /// <summary>A copy of the built-in plain Template (black, "body" and "copyright") with a new Id.</summary>
    public static Template New(string name) =>
        TemplateResolver.Fallback with { Id = Id<Template>.New(), Name = name };

    /// <summary>An independent copy named "… (copy)", or "… (copy 2)" when that is taken.</summary>
    public static Template Duplicate(Template template, IEnumerable<Template> existing) =>
        template with { Id = Id<Template>.New(), Name = UniqueName(template.Name + " (copy)", existing, " (copy {0})", template.Name) };

    /// <summary><paramref name="name"/>, or "name 2", "name 3" … when another Template has it (ignoring case).</summary>
    public static string UniqueName(string name, IEnumerable<Template> existing) => UniqueName(name, existing, " {0}", name);

    public static TemplateEditResult Rename(Template template, string name, IEnumerable<Template> existing)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0) return new(template, EmptyNameReason);
        if (existing.FirstOrDefault(t => t.Id != template.Id && SameName(t.Name, trimmed)) is { } other)
            return new(template, DuplicateNameReason(other.Name));
        return new(template with { Name = trimmed });
    }

    /// <summary>A new content box at the centre, named "box 2", "box 3" … (decision 7).</summary>
    public static TemplateEditResult AddBox(Template template)
    {
        var n = 2;
        while (Find(template, $"box {n}") is not null) n++;
        var box = new TemplateBox { Name = $"box {n}", Geometry = new RectRelative(0.3, 0.35, 0.4, 0.3) };
        return new(template with { Boxes = template.Boxes.Add(box) });
    }

    public static TemplateEditResult RenameBox(Template template, string boxName, string newName)
    {
        if (Find(template, boxName) is not { } box) return new(template, UnknownBoxReason);
        var trimmed = newName.Trim();
        if (trimmed.Length == 0) return new(template, EmptyBoxNameReason);
        if (template.Boxes.FirstOrDefault(b => b != box && SameName(b.Name, trimmed)) is { } other)
            return new(template, DuplicateBoxReason(other.Name));
        return Replace(template, box, box with { Name = trimmed });
    }

    /// <summary>Removes a box. The last content box can't go; the copyright box always can.</summary>
    public static TemplateEditResult RemoveBox(Template template, string boxName)
    {
        if (Find(template, boxName) is not { } box) return new(template, UnknownBoxReason);
        if (!box.IsCopyrightBox && ContentBoxes(template) == 1) return new(template, LastContentBoxReason);
        return new(template with { Boxes = template.Boxes.Remove(box) });
    }

    /// <summary>Marks one box as the copyright box (CCLI-004), unmarking any other; null leaves none.</summary>
    public static TemplateEditResult SetCopyrightBox(Template template, string? boxName)
    {
        TemplateBox? target = null;
        if (boxName is not null)
        {
            target = Find(template, boxName);
            if (target is null) return new(template, UnknownBoxReason);
            if (!target.IsCopyrightBox && ContentBoxes(template) == 1) return new(template, LastContentBoxReason);
        }

        return new(template with { Boxes = [.. template.Boxes.Select(b => b with { IsCopyrightBox = b == target })] });
    }

    /// <summary>Moves or resizes a box, kept inside the canvas and at least <see cref="MinBoxSize"/> each way.</summary>
    public static TemplateEditResult MoveBox(Template template, string boxName, RectRelative geometry) =>
        Find(template, boxName) is { } box
            ? Replace(template, box, box with { Geometry = Clamp(geometry) })
            : new(template, UnknownBoxReason);

    public static TemplateEditResult SetDefaults(Template template, string boxName, TextDefaults defaults) =>
        Find(template, boxName) is { } box
            ? Replace(template, box, box with { Defaults = defaults })
            : new(template, UnknownBoxReason);

    public static TemplateEditResult SetBackground(Template template, Background background) =>
        new(template with { Background = background });

    /// <summary>The Template's Picture Boxes (SLD-033), changed through <see cref="PictureBoxEditing"/>. Nothing binds to a picture, so this never refuses.</summary>
    public static Template SetPictureBoxes(Template template, ImmutableArray<SlidePictureBox> boxes) =>
        template with { PictureBoxes = boxes };

    /// <summary>Any box (copyright included) by name, ignoring case.</summary>
    public static TemplateBox? Find(Template template, string boxName) =>
        template.Boxes.FirstOrDefault(b => SameName(b.Name, boxName));

    public static RectRelative Clamp(RectRelative g)
    {
        var width = Math.Clamp(g.Width, MinBoxSize, 1);
        var height = Math.Clamp(g.Height, MinBoxSize, 1);
        return new RectRelative(Math.Clamp(g.X, 0, 1 - width), Math.Clamp(g.Y, 0, 1 - height), width, height);
    }

    private static TemplateEditResult Replace(Template template, TemplateBox box, TemplateBox changed) =>
        new(template with { Boxes = template.Boxes.Replace(box, changed) });

    private static int ContentBoxes(Template template) => template.Boxes.Count(b => !b.IsCopyrightBox);

    private static bool SameName(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string UniqueName(string first, IEnumerable<Template> existing, string numbered, string stem)
    {
        var names = existing.Select(t => t.Name).ToList();
        var name = first;
        for (var n = 2; names.Any(t => SameName(t, name)); n++)
            name = stem + string.Format(System.Globalization.CultureInfo.InvariantCulture, numbered, n);
        return name;
    }
}
