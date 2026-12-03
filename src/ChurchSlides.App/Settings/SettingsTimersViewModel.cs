using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Settings;

/// <summary>
/// Settings ▸ Timers (C5.1c decisions 3-5, TMR-001): a row per Library Timer, A–Z, with the Catalog Shows that use it.
/// Add Timer… asks a name; names can't be changed afterwards. Remove asks first when Shows use the Timer. Changes go to
/// the form's Timer list through <c>change</c> and are saved with the other Library settings. Use on the UI thread.
/// </summary>
public sealed class SettingsTimersViewModel : ObservableObject
{
    public const string NotUsed = "Not used by any Show";

    private readonly Func<LibrarySettings> library;
    private readonly Action<LibrarySettings> change;
    private readonly Func<IReadOnlyList<Show>> shows;
    private readonly ISettingsPrompts prompts;
    private IReadOnlyList<SettingsTimerRow> rows = [];
    private ImmutableArray<CountdownTimer> shown;

    /// <param name="library">The form's Library settings, with its edited Timer list.</param>
    /// <param name="change">Takes edited settings; only their Timer list is used.</param>
    /// <param name="shows">The Catalog Shows, for Used in.</param>
    internal SettingsTimersViewModel(Func<LibrarySettings> library, Action<LibrarySettings> change, Func<IReadOnlyList<Show>> shows, ISettingsPrompts prompts)
    {
        this.library = library;
        this.change = change;
        this.shows = shows;
        this.prompts = prompts;
    }

    public IReadOnlyList<SettingsTimerRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    /// <summary>Decision 4: "Remove Countdown? 2 Shows use it: Countdown loop, Welcome. Their Timer boxes will be empty."</summary>
    public static string RemoveQuestion(string name, IReadOnlyList<string> titles) =>
        $"Remove {name}? {titles.Count} {(titles.Count == 1 ? "Show uses" : "Shows use")} it: {string.Join(", ", titles)}. Their Timer boxes will be empty.";

    /// <summary>Add Timer…: asks a name; a bad or taken one is refused with the reason (TMR-001).</summary>
    public void Add()
    {
        if (prompts.AskTimerName() is not { } name || name.Trim().Length == 0) return;
        var result = TimerListEditing.Add(library(), name);
        if (result.Succeeded) change(result.Settings);
        else prompts.ShowError(result.RefusedReason!);
    }

    /// <summary>Remove (decision 4): on any Timer, asking first when Shows use it.</summary>
    public void Remove(string name)
    {
        var settings = library();
        var row = TimerListEditing.Rows(settings, shows()).FirstOrDefault(r => r.Name == name);
        if (row is null) return;
        if (row.IsUsed && !prompts.Confirm(RemoveQuestion(row.Name, Titles(row)), "Remove")) return;
        change(TimerListEditing.Remove(settings, name));
    }

    /// <summary>
    /// Recomputes the rows when the Timer list changed, or always when <paramref name="force"/> (Shows changed). Rows keep
    /// their objects while the names stay in place.
    /// </summary>
    internal void Refresh(bool force = false)
    {
        var settings = library();
        if (!force && shown == settings.Timers) return;
        shown = settings.Timers;

        var domainRows = TimerListEditing.Rows(settings, shows());
        string UsedIn(TimerRow row) => row.IsUsed ? string.Join(", ", Titles(row)) : NotUsed;
        if (rows.Count == domainRows.Length && rows.Zip(domainRows).All(p => p.First.Name == p.Second.Name))
        {
            for (var i = 0; i < domainRows.Length; i++) rows[i].Update(domainRows[i], UsedIn(domainRows[i]));
        }
        else
        {
            Rows = [.. domainRows.Select(r => new SettingsTimerRow(r, UsedIn(r), Apply))];
        }
    }

    private List<string> Titles(TimerRow row)
    {
        var titles = shows().ToDictionary(s => s.Id, s => s.Title);
        return [.. row.UsedIn.Select(id => titles[id])];
    }

    private void Apply(Func<LibrarySettings, LibrarySettings> edit)
    {
        var before = library();
        var after = edit(before);
        if (!ReferenceEquals(after, before)) change(after);
    }
}
