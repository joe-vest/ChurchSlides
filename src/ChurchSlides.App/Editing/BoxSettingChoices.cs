using System.Globalization;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>One entry of a <see cref="SymbolDropDown"/>: its name and the key of its icon in <c>EditorIcons.xaml</c>.</summary>
public record BoxSettingEntry(string Name, string Icon);

/// <summary>An entry with the value it sets; null is "the Template's value" (the Show Editor's first entry).</summary>
public sealed record BoxSettingEntry<T>(T? Value, string Name, string Icon) : BoxSettingEntry(Name, Icon) where T : struct;

/// <summary>
/// The entries of a box setting's drop-down (Align, Vertical, Line spacing), the one checked and the icon its button shows
/// (C11.3 decision 8, SLD-023). Headless, so it is unit tested; the window only draws it.
/// </summary>
public sealed record BoxSettingChoices<T>(IReadOnlyList<BoxSettingEntry<T>> Entries, int Checked, string ShownIcon) where T : struct
{
    public BoxSettingEntry<T> CheckedEntry => Entries[Checked];
}

public static class BoxSettingChoices
{
    /// <summary>The line spacings offered (SLD-023).</summary>
    public static readonly IReadOnlyList<double> Spacings = [0.8, 1.0, 1.2, 1.5, 2.0];

    public const string SpacingIcon = "Icon.LineSpacing";

    public static string IconOf(HorizontalAlign align) => "Icon.Align" + align;

    public static string IconOf(VerticalAlign align) => "Icon.Align" + align;

    public static string SpacingName(double spacing) => spacing.ToString("0.0#", CultureInfo.CurrentCulture);

    // ---- Show Editor: "Template (…)" first, then the box's own values ----

    /// <summary>The Show Editor's Align: <paramref name="own"/> is the box's value (null: on Template), <paramref name="template"/> the Template's.</summary>
    public static BoxSettingChoices<HorizontalAlign> HAlign(HorizontalAlign? own, HorizontalAlign template) =>
        ForShow(own, template, Enum.GetValues<HorizontalAlign>(), a => a.ToString(), IconOf);

    public static BoxSettingChoices<VerticalAlign> VAlign(VerticalAlign? own, VerticalAlign template) =>
        ForShow(own, template, Enum.GetValues<VerticalAlign>(), a => a.ToString(), IconOf);

    public static BoxSettingChoices<double> LineSpacing(double? own, double template) =>
        ForShow(own, template, WithOdd(own), SpacingName, _ => SpacingIcon);

    // ---- Template Editor: the Template's own values, no Template entry ----

    public static BoxSettingChoices<HorizontalAlign> HAlign(HorizontalAlign value) =>
        ForTemplate(value, Enum.GetValues<HorizontalAlign>(), a => a.ToString(), IconOf);

    public static BoxSettingChoices<VerticalAlign> VAlign(VerticalAlign value) =>
        ForTemplate(value, Enum.GetValues<VerticalAlign>(), a => a.ToString(), IconOf);

    public static BoxSettingChoices<double> LineSpacing(double value) =>
        ForTemplate(value, WithOdd(value), SpacingName, _ => SpacingIcon);

    /// <summary>The offered spacings, with a value that isn't one of them (a hand-edited file) added in its place in order.</summary>
    private static IReadOnlyList<double> WithOdd(double? value) =>
        value is { } v && !Spacings.Contains(v) ? [.. Spacings.Append(v).Order()] : Spacings;

    private static BoxSettingChoices<T> ForShow<T>(T? own, T template, IReadOnlyList<T> values, Func<T, string> name, Func<T, string> icon)
        where T : struct
    {
        var entries = new List<BoxSettingEntry<T>> { new(null, $"Template ({name(template)})", icon(template)) };
        entries.AddRange(values.Select(v => new BoxSettingEntry<T>(v, name(v), icon(v))));
        var shown = own ?? template;
        var index = own is { } o ? values.ToList().IndexOf(o) + 1 : 0;
        return new(entries, index, icon(shown));
    }

    private static BoxSettingChoices<T> ForTemplate<T>(T value, IReadOnlyList<T> values, Func<T, string> name, Func<T, string> icon)
        where T : struct
    {
        var entries = values.Select(v => new BoxSettingEntry<T>(v, name(v), icon(v))).ToList();
        return new(entries, Math.Max(0, values.ToList().IndexOf(value)), icon(value));
    }
}
