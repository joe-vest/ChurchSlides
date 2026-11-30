using System.Windows;
using System.Windows.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Editing;

/// <summary>The temporary list of the Library's Shows behind Edit Show… (C2.3 decision 2). C2.4 replaces it with the Catalog.</summary>
public partial class ShowPicker : Window
{
    private readonly IReadOnlyList<Show> shows;

    private ShowPicker(IReadOnlyList<Show> shows)
    {
        InitializeComponent();
        this.shows = shows;
        List.ItemsSource = shows;
        Loaded += (_, _) => Filter.Focus();
    }

    /// <summary>The chosen Show, or null when cancelled.</summary>
    public static Id<Show>? Choose(Window owner, IReadOnlyList<Show> shows)
    {
        var picker = new ShowPicker(shows) { Owner = owner };
        return picker.ShowDialog() == true && picker.List.SelectedItem is Show show ? show.Id : null;
    }

    private void OnFilter(object sender, RoutedEventArgs e)
    {
        var text = Filter.Text.Trim();
        var matches = shows.Where(s => s.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        List.ItemsSource = matches;
        List.SelectedIndex = matches.Count > 0 ? 0 : -1;
    }

    private void OnFilterKey(object sender, KeyEventArgs e)
    {
        var step = e.Key switch { Key.Down => 1, Key.Up => -1, _ => 0 };
        if (step == 0) return;
        List.SelectedIndex = Math.Clamp(List.SelectedIndex + step, 0, List.Items.Count - 1);
        List.ScrollIntoView(List.SelectedItem);
        e.Handled = true;
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is null && List.Items.Count > 0) List.SelectedIndex = 0;
        if (List.SelectedItem is not null) DialogResult = true;
    }
}
