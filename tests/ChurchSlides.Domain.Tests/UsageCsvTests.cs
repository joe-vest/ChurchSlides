using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Tests;

/// <summary>The CCLI report CSV (CCLI-020).</summary>
public class UsageCsvTests
{
    private static readonly DateOnly From = new(2026, 1, 1);
    private static readonly DateOnly To = new(2026, 12, 6);

    private static UsageLogEntry Entry(string number, string title, string? authors = "Writer") =>
        new() { ShowId = Fx.I<Show>(1), Title = title, Authors = authors, CcliSongNumber = number, Reportable = true };

    private static ServiceUsageLog Log(int service, DateOnly date, params UsageLogEntry[] entries) => new()
    {
        ServiceId = Fx.I<Service>(service),
        ServiceName = $"Service {service}",
        ServiceDate = date,
        LoggedAt = DateTimeOffset.UnixEpoch,
        Entries = [.. entries],
    };

    private static string[] Lines(string csv)
    {
        Assert.EndsWith("\r\n", csv, StringComparison.Ordinal);
        return csv[..^2].Split("\r\n");
    }

    [Fact]
    public void CCLI_020_header_and_one_row_per_number_counting_distinct_services()
    {
        var logs = new[]
        {
            Log(1, new(2026, 3, 1), Entry("111", "Morning Light"), Entry("222", "River of Grace"), Entry("111", "Morning Light")),
            Log(2, new(2026, 3, 8), Entry("111", "Morning Light")),
        };

        var lines = Lines(UsageCsv.Write(logs, From, To));

        Assert.Equal(["CCLI Song Number,Title,Authors,Uses", "111,Morning Light,Writer,2", "222,River of Grace,Writer,1"], lines);
    }

    [Fact]
    public void CCLI_020_the_range_includes_both_ends()
    {
        var logs = new[]
        {
            Log(1, From.AddDays(-1), Entry("111", "Before")),
            Log(2, From, Entry("222", "First")),
            Log(3, To, Entry("333", "Last")),
            Log(4, To.AddDays(1), Entry("444", "After")),
        };

        var lines = Lines(UsageCsv.Write(logs, From, To));

        Assert.Equal(["CCLI Song Number,Title,Authors,Uses", "222,First,Writer,1", "333,Last,Writer,1"], lines);
    }

    [Fact]
    public void CCLI_020_title_and_authors_come_from_the_latest_service_and_rows_sort_by_title()
    {
        var logs = new[]
        {
            Log(2, new(2026, 6, 1), Entry("111", "Zion (new title)", "New Writer")),
            Log(1, new(2026, 2, 1), Entry("111", "Old title", "Old Writer")),
            Log(3, new(2026, 4, 1), Entry("222", "Abide", null)),
        };

        var lines = Lines(UsageCsv.Write(logs, From, To));

        Assert.Equal(["CCLI Song Number,Title,Authors,Uses", "222,Abide,,1", "111,Zion (new title),New Writer,2"], lines);
    }

    [Fact]
    public void CCLI_020_commas_quotes_and_line_breaks_are_quoted()
    {
        var logs = new[] { Log(1, To, Entry("111", "Holy, Holy", "Ann \"Nan\" Lee\nand Bo")) };

        var csv = UsageCsv.Write(logs, From, To);

        Assert.Equal("CCLI Song Number,Title,Authors,Uses\r\n111,\"Holy, Holy\",\"Ann \"\"Nan\"\" Lee\nand Bo\",1\r\n", csv);
    }

    [Fact]
    public void CCLI_020_the_file_is_utf8_with_a_byte_order_mark()
    {
        Assert.Equal([0xEF, 0xBB, 0xBF], UsageCsv.Encoding.GetPreamble());
        Assert.Equal("CCLI Song Number,Title,Authors,Uses\r\n", UsageCsv.Write([], From, To));
    }

    [Fact]
    public void CCLI_020_only_reportable_entries_are_exported()
    {
        var logs = new[]
        {
            Log(1, To,
                Entry("111", "Morning Light"),
                new UsageLogEntry { ShowId = Fx.I<Show>(2), Title = "Welcome" },
                Entry("222", "Amazing Grace") with { Reportable = false }),
        };

        var lines = Lines(UsageCsv.Write(logs, From, To));

        Assert.Equal(["CCLI Song Number,Title,Authors,Uses", "111,Morning Light,Writer,1"], lines);
    }
}
