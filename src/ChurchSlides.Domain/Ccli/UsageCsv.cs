using System.Globalization;
using System.Text;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain.Ccli;

/// <summary>
/// The CCLI report (CCLI-020): reportable entries only, one row per CCLI song number over the Services dated in a range, Uses counting distinct
/// Services. Title and Authors come from the entry with the latest Service date. Sorted by Title. RFC 4180 quoting, CRLF.
/// </summary>
public static class UsageCsv
{
    public const string Header = "CCLI Song Number,Title,Authors,Uses";

    /// <summary>UTF-8 with a byte order mark, so Excel reads accents right.</summary>
    public static readonly Encoding Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

    /// <param name="from">The first Service date included.</param>
    /// <param name="to">The last Service date included.</param>
    public static string Write(IEnumerable<ServiceUsageLog> logs, DateOnly from, DateOnly to)
    {
        var rows = logs
            .Where(log => log.ServiceDate >= from && log.ServiceDate <= to)
            .SelectMany(log => log.Entries.Where(entry => entry.Reportable).Select(entry => (log, entry)))
            .GroupBy(x => x.entry.CcliSongNumber ?? "", StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var latest = group.MaxBy(x => x.log.ServiceDate).entry;
                var uses = group.Select(x => x.log.ServiceId).Distinct().Count();
                return (Number: group.Key, latest.Title, Authors: latest.Authors ?? "", Uses: uses);
            })
            .OrderBy(row => row.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.Number, StringComparer.Ordinal);

        var csv = new StringBuilder().Append(Header).Append("\r\n");
        foreach (var row in rows)
        {
            csv.Append(Field(row.Number)).Append(',')
                .Append(Field(row.Title)).Append(',')
                .Append(Field(row.Authors)).Append(',')
                .Append(row.Uses.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
        }

        return csv.ToString();
    }

    private static string Field(string value) =>
        value.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
}
