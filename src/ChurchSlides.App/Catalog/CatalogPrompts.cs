using System.Windows;
using Microsoft.Win32;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Catalog;

/// <summary>The Catalog's questions as small dialogs over <see cref="Owner"/>.</summary>
public sealed class CatalogPrompts : ICatalogPrompts
{
    public Window? Owner { get; set; }

    public NewShowAnswer? AskNewShow(string heading, IReadOnlyList<Category> categories, Id<Category> preset)
    {
        var (index, text, choice, _) = PromptDialog.Show(
            Owner, $"{heading}: type a title and choose a Category.", [heading, "Cancel"], withText: true,
            choices: Names(categories), choice: IndexOf(categories, preset));
        return index == 0 && choice >= 0 ? new NewShowAnswer(text ?? "", categories[choice].Id) : null;
    }

    public string? AskText(string message, string initial) =>
        PromptDialog.Show(Owner, message, ["OK", "Cancel"], withText: true, text: initial).Text;

    public Id<Category>? AskCategory(string message, IReadOnlyList<Category> categories, Id<Category>? preset)
    {
        var (_, _, choice, _) = PromptDialog.Show(Owner, message, ["OK", "Cancel"], withText: false, choices: Names(categories), choice: IndexOf(categories, preset));
        return choice >= 0 ? categories[choice].Id : null;
    }

    public bool Confirm(string message, string action) =>
        PromptDialog.Show(Owner, message, [action, "Cancel"], withText: false).Index == 0;

    public string? ChooseFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog(Owner) == true ? dialog.FolderName : null;
    }

    public void ShowError(string message)
    {
        if (Owner is { } owner) MessageBox.Show(owner, message, "ChurchSlides");
        else MessageBox.Show(message, "ChurchSlides");
    }

    private static string[] Names(IReadOnlyList<Category> categories) => [.. categories.Select(c => c.Name)];

    private static int IndexOf(IReadOnlyList<Category> categories, Id<Category>? id) =>
        categories.ToList().FindIndex(c => c.Id == id);
}
