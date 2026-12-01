using System.Windows;
using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Services;

/// <summary>A Service's name and date, as typed in the New or Duplicate dialog (C2.5 decision 4).</summary>
public sealed record ServiceNameAnswer(string Name, DateOnly Date);

/// <summary>Editing a Song's slides from a Service (SVC-022, Q-002).</summary>
public enum SongEditChoice { Catalog, Copy, Cancel }

/// <summary>The questions the Services window and the Service editor ask. The windows show dialogs; tests answer from queues.</summary>
public interface IServicePrompts : IEditorPrompts
{
    /// <summary>New or Duplicate: a name and a date, preset. Null when cancelled.</summary>
    ServiceNameAnswer? AskNameAndDate(string heading, string name, DateOnly date);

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
}
