using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ChurchSlides.App.Settings;

namespace ChurchSlides.App.Editing;

/// <summary>
/// A row of a font menu: a font (<see cref="Name"/> is what's typed and stored, <see cref="Display"/> what's shown) or the
/// divider after the standard fonts. <see cref="IsStandard"/> keeps a standard font's row apart from its A–Z row.
/// </summary>
public sealed record FontMenuItem(string Name, string Display, bool IsDivider = false, bool IsStandard = false);

/// <summary>
/// The Show Editor's and Template Editor's font menus (SLD-021e, C10.9 decision 6): the Library's standard fonts in list
/// order, one not installed here marked; a divider; then every installed font A–Z, standard ones included. No standard
/// fonts: no divider, the installed fonts only. Built each time a menu opens, so a Settings save shows at once.
/// </summary>
public static class FontMenu
{
    public static IReadOnlyList<FontMenuItem> Build(IEnumerable<string> standard, InstalledFonts installed)
    {
        var menu = standard
            .Select(name => new FontMenuItem(name, installed.Contains(name) ? name : name + SettingsFontRow.NotInstalled, IsStandard: true))
            .ToList();
        if (menu.Count > 0) menu.Add(new FontMenuItem("", "", IsDivider: true));
        menu.AddRange(installed.Names.Select(name => new FontMenuItem(name, name)));
        return menu;
    }

    /// <summary>
    /// Makes <paramref name="box"/> a font menu: rows show <see cref="FontMenuItem.Display"/>, typing matches and fills in
    /// <see cref="FontMenuItem.Name"/>, the divider is a line that can't be chosen, and the rows are built afresh from
    /// <paramref name="menu"/> each time it opens, keeping what's typed.
    /// </summary>
    public static void Attach(ComboBox box, Func<IReadOnlyList<FontMenuItem>> menu)
    {
        var divider = new DataTrigger { Binding = new Binding(nameof(FontMenuItem.IsDivider)), Value = true };
        divider.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        divider.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = new FrameworkElementFactory(typeof(Separator)) }));
        var style = new Style(typeof(ComboBoxItem));
        style.Triggers.Add(divider);
        box.ItemContainerStyle = style;
        box.DisplayMemberPath = nameof(FontMenuItem.Display);
        TextSearch.SetTextPath(box, nameof(FontMenuItem.Name));
        box.ItemsSource = menu();
        box.DropDownOpened += (_, _) =>
        {
            var items = menu();
            if (box.ItemsSource is IEnumerable<FontMenuItem> shown && shown.SequenceEqual(items)) return;
            var text = box.Text;
            box.ItemsSource = items;
            box.Text = text;
        };
    }

    /// <summary>The font chosen in a menu <see cref="Attach"/> made, or null.</summary>
    public static string? Chosen(ComboBox box) => box.SelectedItem is FontMenuItem { IsDivider: false } item ? item.Name : null;
}
