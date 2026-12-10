using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Catalog;

public sealed record NewShowAnswer(string Title, Id<Category> CategoryId);

/// <summary>The Catalog's and Categories dialog's questions (faked in tests). Null or false means cancelled.</summary>
public interface ICatalogPrompts
{
    /// <summary>New Song / New Presentation: a title and a Category, preset to <paramref name="preset"/> (decision 4).</summary>
    NewShowAnswer? AskNewShow(string heading, IReadOnlyList<Category> categories, Id<Category> preset);

    string? AskText(string message, string initial);

    Id<Category>? AskCategory(string message, IReadOnlyList<Category> categories, Id<Category>? preset);

    bool Confirm(string message, string action);

    /// <summary>A folder picker titled <paramref name="title"/>; null when cancelled.</summary>
    string? ChooseFolder(string title);

    void ShowError(string message);
}
