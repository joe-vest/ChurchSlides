using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Services;

/// <summary>A Service's name and date, as typed in the Duplicate dialog (C2.5 decision 4).</summary>
public sealed record ServiceNameAnswer(string Name, DateOnly Date);

/// <summary>The New Service dialog's answer (SVC-003): a name, a date and the Service Template to start from (null for Blank).</summary>
public sealed record NewServiceAnswer(string Name, DateOnly Date, Id<ServiceTemplate>? TemplateId);

/// <summary>Editing a Song's slides from a Service (SVC-022, Q-002).</summary>
public enum SongEditChoice { Catalog, Copy, Cancel }

/// <summary>The questions the Services window and the Service editor ask. The windows show dialogs; tests answer from queues.</summary>
public interface IServicePrompts : IEditorPrompts
{
    /// <summary>Duplicate: a name and a date, preset. Null when cancelled.</summary>
    ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date);

    /// <summary>
    /// New Service (SVC-003, C3.3 decision 6): "Start from" Blank or one of <paramref name="templates"/>, a name and a date,
    /// all preset. Null when cancelled.
    /// </summary>
    NewServiceAnswer? AskNewService(IReadOnlyList<ServiceTemplate> templates, Id<ServiceTemplate>? startFrom, string name, DateOnly date);

    /// <summary>A one-line text question (renaming a Service Template). Null when cancelled.</summary>
    string? AskText(string heading, string message, string text);

    /// <summary>Add or Edit Placeholder (SVC-002, SVC-031): its label and filters. Null when cancelled.</summary>
    PlaceholderSpec? AskPlaceholder(string heading, PlaceholderSpec? current, IReadOnlyList<Category> categories);

    /// <summary>Save as Service Template (SVC-005): the name, with the items that will be left out listed. Null when cancelled.</summary>
    string? AskServiceTemplateName(string name, IReadOnlyList<LeftOutItem> leftOut);

    /// <summary>True when the operator pressed <paramref name="action"/>.</summary>
    bool Confirm(string message, string action);

    /// <summary>SVC-022: edit the catalog Song (the default) or a copy for this Service only.</summary>
    SongEditChoice AskSongEdit(string title);
}

/// <summary>The Service questions as small dialogs over <see cref="WindowPrompts.Owner"/>.</summary>
public sealed class ServicePrompts(Window? owner) : WindowPrompts(owner), IServicePrompts
{
    public ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date)
    {
        var (index, text, _, picked) = PromptDialog.Show(Owner, $"{heading}: type a name and choose the date.", [heading, "Cancel"], withText: true, text: name, date: date);
        return index == 0 ? new ServiceNameAnswer(text ?? "", picked ?? date) : null;
    }

    public NewServiceAnswer? AskNewService(IReadOnlyList<ServiceTemplate> templates, Id<ServiceTemplate>? startFrom, string name, DateOnly date)
    {
        var from = new ComboBox { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), ItemsSource = new[] { "Blank" }.Concat(templates.Select(t => t.Name)).ToList() };
        from.SelectedIndex = Math.Max(0, templates.ToList().FindIndex(t => t.Id == startFrom) + 1);
        var nameBox = new TextBox { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), Text = name };
        var picker = new DatePicker { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), SelectedDate = date.ToDateTime(TimeOnly.MinValue) };
        var preset = name;
        from.SelectionChanged += (_, _) =>
        {
            // The name follows the template while the operator hasn't typed their own.
            if (nameBox.Text != preset) return;
            preset = from.SelectedIndex > 0 ? templates[from.SelectedIndex - 1].Name : "";
            nameBox.Text = preset;
        };

        var panel = Panel("New Service");
        Field(panel, "Start from", from);
        Field(panel, "Name", nameBox);
        Field(panel, "Date", picker);
        if (!Dialog.Show(Owner, panel, "Create", "Cancel", nameBox)) return null;
        return new NewServiceAnswer(
            nameBox.Text,
            picker.SelectedDate is { } picked ? DateOnly.FromDateTime(picked) : date,
            from.SelectedIndex > 0 ? templates[from.SelectedIndex - 1].Id : null);
    }

    public string? AskText(string heading, string message, string text)
    {
        var (index, typed, _, _) = PromptDialog.Show(Owner, message, [heading, "Cancel"], withText: true, text: text);
        return index == 0 ? typed ?? "" : null;
    }

    public PlaceholderSpec? AskPlaceholder(string heading, PlaceholderSpec? current, IReadOnlyList<Category> categories)
    {
        var label = new TextBox { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), Text = current?.Label ?? "" };
        var category = new ComboBox { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), ItemsSource = new[] { "Any" }.Concat(categories.Select(c => c.Name)).ToList() };
        category.SelectedIndex = Math.Max(0, categories.ToList().FindIndex(c => c.Id == current?.CategoryFilter) + 1);
        var kinds = new (string Name, ShowKind? Kind)[] { ("Any", null), ("Songs", ShowKind.Song), ("Presentations", ShowKind.Presentation) };
        var kind = new ComboBox { MinWidth = 280, Margin = new Thickness(0, 0, 0, 12), ItemsSource = kinds.Select(k => k.Name).ToList() };
        kind.SelectedIndex = Math.Max(0, Array.FindIndex(kinds, k => k.Kind == current?.KindFilter));

        var panel = Panel(heading);
        Field(panel, "Label", label);
        Field(panel, "Category", category);
        Field(panel, "Kind", kind);
        if (!Dialog.Show(Owner, panel, "OK", "Cancel", label)) return null;
        return new PlaceholderSpec
        {
            Label = label.Text,
            CategoryFilter = category.SelectedIndex > 0 ? categories[category.SelectedIndex - 1].Id : null,
            KindFilter = kinds[Math.Max(0, kind.SelectedIndex)].Kind,
        };
    }

    public string? AskServiceTemplateName(string name, IReadOnlyList<LeftOutItem> leftOut)
    {
        var box = new TextBox { MinWidth = 320, Margin = new Thickness(0, 0, 0, 12), Text = name };
        var panel = Panel("Save as Service Template");
        Field(panel, "Name", box);
        if (leftOut.Count > 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = "Left out: " + string.Join("; ", leftOut),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 440,
                Foreground = Brushes.DarkRed,
                Margin = new Thickness(0, 0, 0, 8),
            });
        }
        panel.Children.Add(new TextBlock { Text = "Variable values are cleared; the names are kept.", Margin = new Thickness(0, 0, 0, 12) });
        return Dialog.Show(Owner, panel, "Save", "Cancel", box) ? box.Text : null;
    }

    public bool Confirm(string message, string action) => Choose(message, action, "Cancel") == 0;

    public SongEditChoice AskSongEdit(string title) =>
        Choose(
            $"\"{title}\" is a Song in the Catalog.\n\nEdit the catalog song (changes every Service), or make a copy for this Service only?",
            "Edit the catalog song", "Make a copy for this Service only", "Cancel") switch
        {
            0 => SongEditChoice.Catalog,
            1 => SongEditChoice.Copy,
            _ => SongEditChoice.Cancel,
        };

    private static StackPanel Panel(string heading)
    {
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = heading, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        return panel;
    }

    private static void Field(StackPanel panel, string caption, Control control)
    {
        panel.Children.Add(new TextBlock { Text = caption, Margin = new Thickness(0, 0, 0, 3) });
        panel.Children.Add(control);
    }
}

/// <summary>A small modal dialog around ready-made controls: the first button is the default, the second cancels.</summary>
internal static class Dialog
{
    /// <returns>True when <paramref name="ok"/> was pressed.</returns>
    public static bool Show(Window? owner, StackPanel panel, string ok, string cancel, Control focus)
    {
        var chosen = false;
        var dialog = new Window
        {
            Title = "ChurchSlides",
            Content = panel,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Owner = owner is { IsLoaded: true } ? owner : null,
        };
        var okButton = new Button { Content = ok, MinWidth = 90, Padding = new Thickness(10, 3, 10, 3), IsDefault = true };
        okButton.Click += (_, _) =>
        {
            chosen = true;
            dialog.Close();
        };
        var cancelButton = new Button { Content = cancel, MinWidth = 90, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0), IsCancel = true };
        cancelButton.Click += (_, _) => dialog.Close();
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(okButton);
        row.Children.Add(cancelButton);
        panel.Children.Add(row);
        dialog.Loaded += (_, _) =>
        {
            Keyboard.Focus(focus);
            if (focus is TextBox box) box.SelectAll();
        };
        dialog.ShowDialog();
        return chosen;
    }
}
