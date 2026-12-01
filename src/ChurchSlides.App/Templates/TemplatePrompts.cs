using System.Windows;
using Microsoft.Win32;
using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Templates;

/// <summary>The Template editor's questions as small dialogs over <see cref="WindowPrompts.Owner"/>.</summary>
public sealed class TemplatePrompts(Window? owner) : WindowPrompts(owner), ITemplateEditorPrompts
{
    public string? AskText(string message, string initial) =>
        PromptDialog.Show(Owner, message, ["OK", "Cancel"], withText: true, text: initial).Text;

    public bool Confirm(string message, string action) => Choose(message, action, "Cancel") == 0;

    public string? ChooseImage()
    {
        var dialog = new OpenFileDialog { Title = "Choose the background image", Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }
}
