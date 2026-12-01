using System.Windows;
using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Services;

/// <summary>A Service's name and date, as typed in the New or Duplicate dialog (C2.5 decision 4).</summary>
public sealed record ServiceNameAnswer(string Name, DateOnly Date);

/// <summary>The questions the Services window and the Service editor ask. The windows show dialogs; tests answer from queues.</summary>
public interface IServicePrompts : IEditorPrompts
{
    /// <summary>New or Duplicate: a name and a date, preset. Null when cancelled.</summary>
    ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date);

    /// <summary>True when the operator pressed <paramref name="action"/>.</summary>
    bool Confirm(string message, string action);
}

/// <summary>The Service questions as small dialogs over <see cref="WindowPrompts.Owner"/>.</summary>
public sealed class ServicePrompts(Window? owner) : WindowPrompts(owner), IServicePrompts
{
    public ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date)
    {
        var (index, text, _, picked) = PromptDialog.Show(Owner, $"{heading}: type a name and choose the date.", [heading, "Cancel"], withText: true, text: name, date: date);
        return index == 0 ? new ServiceNameAnswer(text ?? "", picked ?? date) : null;
    }

    public bool Confirm(string message, string action) => Choose(message, action, "Cancel") == 0;
}
