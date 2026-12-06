using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Check;

namespace ChurchSlides.App;

/// <summary>One row of the check panel. A row naming a Show or a slide opens it (CHK-003); Library and display rows don't.</summary>
public sealed record CheckRow(CheckWarning Warning)
{
    public string Message => Warning.Message;

    public bool CanOpen => Warning.ItemId is not null;
}

/// <summary>
/// The pre-service check panel on Home (CHK-001..003, C6.2 decisions 5, 6 and 10): the visible warnings, × to dismiss
/// one, "n dismissed · Show again" and Check again. Runs only when asked (decision 8); nothing waits on it (DEC-012).
/// A dismissal that couldn't be saved stays hidden until the app closes or Show again.
/// </summary>
public sealed class CheckPanelViewModel : ObservableObject
{
    private readonly Func<CheckInput?> input;
    private readonly CheckDismissals dismissals;
    private readonly Action<Exception> failed;
    private readonly HashSet<(Id<Service> Service, string Rule, string Target)> hiddenThisRun = [];
    private Id<Service>? serviceId;
    private IReadOnlyList<CheckWarning> warnings = [];
    private IReadOnlyList<CheckRow> rows = [];
    private int dismissedCount;

    /// <param name="input">What to check: the open Service and the App's inputs; null when no Service is open.</param>
    /// <param name="failed">A check that threw: logged by the caller, the panel shows no rows (SAFE-006).</param>
    public CheckPanelViewModel(Func<CheckInput?> input, CheckDismissals dismissals, Action<Exception> failed)
    {
        this.input = input;
        this.dismissals = dismissals;
        this.failed = failed;
        DismissCommand = new RelayCommand<CheckRow>(Dismiss);
        ShowAgainCommand = new RelayCommand(ShowAgain);
        CheckAgainCommand = new RelayCommand(Run);
        OpenCommand = new RelayCommand<CheckRow>(row => OpenRequested?.Invoke(row!.Warning), row => row?.CanOpen == true);
    }

    /// <summary>× on a row (CHK-002): saved in the Service state file.</summary>
    public IRelayCommand<CheckRow> DismissCommand { get; }

    /// <summary>Clears this Service's dismissals (CHK-002, decision 5).</summary>
    public IRelayCommand ShowAgainCommand { get; }

    public IRelayCommand CheckAgainCommand { get; }

    /// <summary>A click on a row with a Show or slide (CHK-003).</summary>
    public IRelayCommand<CheckRow> OpenCommand { get; }

    public event Action<CheckWarning>? OpenRequested;

    public IReadOnlyList<CheckRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    /// <summary>"Check: 3 warnings".</summary>
    public string Header => Rows.Count switch
    {
        0 => "Check: no warnings",
        1 => "Check: 1 warning",
        var n => $"Check: {n} warnings",
    };

    public bool HasDismissed => dismissedCount > 0;

    public string DismissedText => $"{dismissedCount} dismissed";

    /// <summary>Runs every rule over the open Service and shows what isn't dismissed (CHK-001).</summary>
    public void Run()
    {
        try
        {
            var checking = input();
            serviceId = checking?.Service.Id;
            warnings = checking is null ? [] : ServiceCheck.Run(checking);
        }
        catch (Exception e)
        {
            failed(e);
            serviceId = null;
            warnings = [];
        }
        Refresh();
    }

    /// <summary>Another Service was opened: nothing shows until the next run.</summary>
    public void Clear()
    {
        serviceId = null;
        warnings = [];
        Refresh();
    }

    private void Dismiss(CheckRow? row)
    {
        if (row is null || serviceId is not { } id) return;
        if (!dismissals.Dismiss(id, row.Warning))
            hiddenThisRun.Add((id, row.Warning.Rule, row.Warning.Target));
        Refresh();
    }

    private void ShowAgain()
    {
        if (serviceId is not { } id) return;
        dismissals.ShowAgain(id);
        hiddenThisRun.RemoveWhere(h => h.Service == id);
        Refresh();
    }

    private void Refresh()
    {
        IReadOnlyList<CheckWarning> visible = serviceId is { } id
            ? [.. ServiceCheck.Visible(warnings, dismissals.Load(id)).Where(w => !hiddenThisRun.Contains((id, w.Rule, w.Target)))]
            : [];
        dismissedCount = warnings.Count - visible.Count;
        Rows = [.. visible.Select(w => new CheckRow(w))];
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(HasDismissed));
        OnPropertyChanged(nameof(DismissedText));
    }
}
