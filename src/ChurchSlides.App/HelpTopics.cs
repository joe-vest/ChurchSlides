using System.Windows;
using System.Windows.Controls;
using ChurchSlides.App.Catalog;
using ChurchSlides.App.Editing;
using ChurchSlides.App.Services;
using ChurchSlides.App.Settings;
using ChurchSlides.App.Templates;

namespace ChurchSlides.App;

/// <summary>
/// Where F1 goes (HLP-002, C11.1 decisions 8 and 11): each window's page in the guide, plus the selected tab's heading.
/// Tabs carry their heading's anchor as <c>HelpTopics.Anchor</c>, since some headers are bound. A test checks every
/// target exists in the built guide.
/// </summary>
public static class HelpTopics
{
    public const string Home = "index";

    public static readonly DependencyProperty AnchorProperty =
        DependencyProperty.RegisterAttached("Anchor", typeof(string), typeof(HelpTopics), new PropertyMetadata(null));

    public static string? GetAnchor(DependencyObject element) => (string?)element.GetValue(AnchorProperty);

    public static void SetAnchor(DependencyObject element, string? value) => element.SetValue(AnchorProperty, value);

    internal static IReadOnlyDictionary<Type, string> Pages { get; } = new Dictionary<Type, string>
    {
        [typeof(MainWindow)] = "screens/home",
        [typeof(OutputWindow)] = "screens/output",
        [typeof(CatalogWindow)] = "screens/catalog",
        [typeof(CategoriesWindow)] = "screens/categories",
        [typeof(ServicesWindow)] = "screens/services",
        [typeof(TemplatesWindow)] = "screens/templates",
        [typeof(SettingsWindow)] = "screens/settings",
        [typeof(ShowEditorWindow)] = "screens/show-editor",
        [typeof(ServiceEditorWindow)] = "screens/service-editor",
        [typeof(TemplateEditorWindow)] = "screens/template-editor",
        [typeof(NewShowFromTextWindow)] = "screens/dialogs#new-show-from-text",
        [typeof(FreeShowImportWindow)] = "screens/dialogs#import-from-freeshow",
        [typeof(InsertScriptureWindow)] = "screens/dialogs#insert-scripture",
        [typeof(UnusedMediaWindow)] = "screens/dialogs#clean-up-unused-media",
        [typeof(PhoneRemoteWindow)] = "screens/dialogs#phone-remote",
        [typeof(LibraryPrompt)] = "start/first-start",
    };

    public static string? PageFor(Type windowType) => Pages.GetValueOrDefault(windowType);

    /// <summary>
    /// The page for <paramref name="window"/> with its selected tab's anchor. A small prompt built in code (a plain
    /// <see cref="Window"/>) takes its owner's page.
    /// </summary>
    public static string? TargetFor(Window window)
    {
        if (PageFor(window.GetType()) is not { } page)
            return window.Owner is { } owner ? TargetFor(owner) : null;
        return WithAnchor(page, window);
    }

    /// <summary><paramref name="page"/> plus the anchor of the selected tab under <paramref name="root"/>, if it has one.</summary>
    internal static string WithAnchor(string page, DependencyObject root) =>
        page.Contains('#', StringComparison.Ordinal) || SelectedAnchor(root) is not { } anchor ? page : page + "#" + anchor;

    private static string? SelectedAnchor(DependencyObject element)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
        {
            if (child is TabItem { IsSelected: true } tab && GetAnchor(tab) is { } anchor)
                return anchor;
            if (child is TabItem { IsSelected: false })
                continue; // a tab that isn't showing can't be the part in use
            if (SelectedAnchor(child) is { } found)
                return found;
        }
        return null;
    }
}
