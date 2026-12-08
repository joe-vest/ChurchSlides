using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Catalog's Last used and Times used figures (CAT-009).</summary>
public class UsageStatisticsTests
{
    private static readonly DateOnly Today = new(2026, 12, 8);

    private static UsageLogEntry Entry(int show, bool reportable = true) => new()
    {
        ShowId = Fx.I<Show>(show),
        Title = $"Show {show}",
        CcliSongNumber = reportable ? "100" : null,
        Reportable = reportable,
    };

    private static ServiceUsageLog Log(int service, DateOnly date, params UsageLogEntry[] entries) => new()
    {
        ServiceId = Fx.I<Service>(service),
        ServiceName = $"Service {service}",
        ServiceDate = date,
        LoggedAt = DateTimeOffset.UnixEpoch,
        Entries = [.. entries],
    };

    private static ShowUseFigures For(IEnumerable<ServiceUsageLog> logs, int show) =>
        UsageStatistics.Figures(logs, Today)[Fx.I<Show>(show)];

    [Fact]
    public void CAT_009_last_used_is_the_latest_Service_date()
    {
        var logs = new[] { Log(1, new(2026, 3, 1), Entry(1)), Log(2, new(2026, 11, 29), Entry(1)), Log(3, new(2026, 6, 7), Entry(1)) };

        Assert.Equal(new DateOnly(2026, 11, 29), For(logs, 1).LastUsed);
    }

    [Fact]
    public void CAT_009_times_used_counts_Services_in_the_12_months_before_today()
    {
        var logs = new[]
        {
            Log(1, new(2025, 6, 1), Entry(1)),
            Log(2, new(2026, 3, 1), Entry(1)),
            Log(3, new(2026, 11, 29), Entry(1)),
            Log(4, new(2026, 12, 13), Entry(1)), // a future-dated Live Service counts too
        };

        Assert.Equal(new ShowUseFigures(new DateOnly(2026, 12, 13), 3), For(logs, 1));
    }

    [Fact]
    public void CAT_009_a_Show_twice_in_one_Service_counts_once()
    {
        var log = Log(1, new(2026, 11, 29), Entry(1), Entry(2), Entry(1));

        // The same Service's log twice (a copied file) still counts once.
        Assert.Equal(1, For([log, log], 1).TimesUsed);
    }

    [Fact]
    public void CAT_009_non_reportable_entries_count()
    {
        var logs = new[] { Log(1, new(2026, 11, 29), Entry(1, reportable: false)), Log(2, new(2026, 12, 6), Entry(1, reportable: false)) };

        Assert.Equal(new ShowUseFigures(new DateOnly(2026, 12, 6), 2), For(logs, 1));
    }

    [Fact]
    public void CAT_009_a_Show_used_only_before_the_window_has_0_times_and_a_last_used_date()
    {
        var figures = UsageStatistics.Figures([Log(1, new(2024, 5, 5), Entry(1))], Today);

        Assert.Equal(new ShowUseFigures(new DateOnly(2024, 5, 5), 0), figures[Fx.I<Show>(1)]);
        Assert.False(figures.ContainsKey(Fx.I<Show>(2)));
    }

    [Fact]
    public void CAT_009_the_window_edge_is_today_minus_one_year()
    {
        var logs = new[] { Log(1, new(2025, 12, 7), Entry(1)), Log(2, new(2025, 12, 8), Entry(1)) };

        Assert.Equal(1, For(logs, 1).TimesUsed);
    }

    [Fact]
    public void CAT_009_mixed_version_1_and_2_logs()
    {
        // A version 1 log read through the migration has only reportable entries; version 2 has every Show.
        var v1 = Log(1, new(2026, 6, 7), Entry(1));
        var v2 = Log(2, new(2026, 11, 29), Entry(1), Entry(2, reportable: false));

        var figures = UsageStatistics.Figures([v1, v2], Today);

        Assert.Equal(new ShowUseFigures(new DateOnly(2026, 11, 29), 2), figures[Fx.I<Show>(1)]);
        Assert.Equal(new ShowUseFigures(new DateOnly(2026, 11, 29), 1), figures[Fx.I<Show>(2)]);
    }
}
