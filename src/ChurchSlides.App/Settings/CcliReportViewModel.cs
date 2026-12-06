using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Settings;

/// <summary>
/// Settings ▸ Library ▸ CCLI report (CCLI-020, C6.1 decision 5): From and To dates, by default 1 January this year to
/// today, and Export CSV… through a Save dialog. Not part of the settings: Save and the dirty mark ignore it. A broken
/// log file is skipped and logged.
/// </summary>
public sealed class CcliReportViewModel : ObservableObject
{
    private readonly IUsageLogRepository logs;
    private readonly ISettingsPrompts prompts;
    private readonly Action<string> log;
    private DateTime from;
    private DateTime to;

    public CcliReportViewModel(IUsageLogRepository logs, IClock clock, ISettingsPrompts prompts, Action<string> log)
    {
        this.logs = logs;
        this.prompts = prompts;
        this.log = log;
        to = clock.Now.Date;
        from = new DateTime(to.Year, 1, 1);
        ExportCommand = new RelayCommand(Export, () => from <= to);
    }

    /// <summary>The first Service date in the report. A date (DatePicker binds to DateTime).</summary>
    public DateTime From
    {
        get => from;
        set
        {
            if (SetProperty(ref from, value.Date)) ExportCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>The last Service date in the report, included.</summary>
    public DateTime To
    {
        get => to;
        set
        {
            if (SetProperty(ref to, value.Date)) ExportCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Export CSV…: asks where to save, then writes the report there.</summary>
    public IRelayCommand ExportCommand { get; }

    /// <summary>"CCLI report 2026-01-01 to 2026-12-06.csv".</summary>
    public string DefaultFileName =>
        string.Create(CultureInfo.InvariantCulture, $"CCLI report {from:yyyy-MM-dd} to {to:yyyy-MM-dd}.csv");

    private void Export()
    {
        if (prompts.ChooseCsvFile(DefaultFileName) is not { } path) return;

        var all = logs.LoadAll();
        foreach (var skipped in all.Skipped) log($"CCLI report: skipped {skipped}");
        var csv = UsageCsv.Write(all.Logs, DateOnly.FromDateTime(from), DateOnly.FromDateTime(to));
        try
        {
            File.WriteAllText(path, csv, UsageCsv.Encoding);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            prompts.ShowError($"The CCLI report can't be saved: {e.Message}");
        }
    }
}
