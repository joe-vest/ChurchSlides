using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Services;

/// <summary>
/// The Service editor's Timers tab (C5.1 decision 9, TMR-001): a row per Timer the Service defines, then one per name
/// the slides use that it doesn't. Add Timer… asks a name; names can't be changed afterwards. Remove only when no slide
/// uses it. Every change goes through the editor's <c>change</c>, so each is one undo step. Use on the UI thread.
/// </summary>
public sealed class ServiceTimersViewModel : ObservableObject
{
    public const string AddMessage = "Timer name (letters, digits and _, no spaces):";
    public const string NotUsed = "Not used by any slide";

    private readonly Func<Service> service;
    private readonly Action<Service> change;
    private readonly Func<Id<Show>, Show?> findShow;
    private readonly IServicePrompts prompts;
    private IReadOnlyList<ServiceTimerRow> rows = [];
    private (ImmutableArray<ServiceItem> Items, ImmutableArray<CountdownTimer> Timers) shown;

    internal ServiceTimersViewModel(Func<Service> service, Action<Service> change, Func<Id<Show>, Show?> findShow, IServicePrompts prompts)
    {
        this.service = service;
        this.change = change;
        this.findShow = findShow;
        this.prompts = prompts;
    }

    public IReadOnlyList<ServiceTimerRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    /// <summary>Names the slides use that the Service doesn't define.</summary>
    public int NotDefinedCount => rows.Count(r => r.IsNotDefined);

    /// <summary>"Timers (1 not defined)", or "Timers".</summary>
    public string Header => NotDefinedCount > 0 ? $"Timers ({NotDefinedCount} not defined)" : "Timers";

    /// <summary>Add Timer…: asks a name; a bad or taken one is refused with the reason (TMR-001).</summary>
    public void Add()
    {
        if (prompts.AskText("Add Timer", AddMessage, "") is not { } name || name.Trim().Length == 0) return;
        var result = ServiceTimers.Add(service(), name);
        if (result.Succeeded) change(result.Service);
        else prompts.ShowError(result.RefusedReason!);
    }

    /// <summary>Define on a used but undefined row: a Timer with the defaults, under the row's spelling.</summary>
    public void Define(string name) => Apply(s => ServiceTimers.Define(s, name));

    /// <summary>Remove on a Timer no slide uses.</summary>
    public void Remove(string name) => Apply(s => ServiceTimers.Remove(s, name, findShow));

    /// <summary>
    /// Recomputes the rows when the items or the Timers changed, or always when <paramref name="force"/> (Shows changed
    /// elsewhere). Rows keep their objects while the names stay in place.
    /// </summary>
    internal void Refresh(Func<Id<ServiceItem>, string> titleOf, bool force = false)
    {
        var current = service();
        if (!force && shown.Items == current.Items && shown.Timers == current.Timers) return;
        shown = (current.Items, current.Timers);

        var domainRows = ServiceTimers.Rows(current, findShow);
        string UsedIn(TimerRow row) => row.IsUsed ? string.Join(", ", row.UsedIn.Select(titleOf)) : NotUsed;
        if (rows.Count == domainRows.Length && rows.Zip(domainRows).All(p => p.First.Name == p.Second.Name))
        {
            for (var i = 0; i < domainRows.Length; i++) rows[i].Update(domainRows[i], UsedIn(domainRows[i]));
        }
        else
        {
            Rows = [.. domainRows.Select(r => new ServiceTimerRow(r, UsedIn(r), Apply))];
        }
        OnPropertyChanged(nameof(NotDefinedCount));
        OnPropertyChanged(nameof(Header));
    }

    private void Apply(Func<Service, Service> edit)
    {
        var before = service();
        var after = edit(before);
        if (!ReferenceEquals(after, before)) change(after);
    }
}
