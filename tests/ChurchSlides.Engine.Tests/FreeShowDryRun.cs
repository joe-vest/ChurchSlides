using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChurchSlides.Domain.Import;
using ChurchSlides.Domain.Text;
using ChurchSlides.Storage;
using Xunit.Abstractions;

namespace ChurchSlides.Engine.Tests;

/// <summary>Runs only when <c>CHURCHSLIDES_FREESHOW</c> names a FreeShow data folder.</summary>
public sealed class FreeShowFactAttribute : FactAttribute
{
    public FreeShowFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("CHURCHSLIDES_FREESHOW") is null)
            Skip = "FreeShow dry run: set CHURCHSLIDES_FREESHOW to a FreeShow data folder (C10.8 dry run).";
    }
}

/// <summary>
/// C10.8a's dry run (IMP-001, IMP-002): reads a real FreeShow folder with the import's rules and writes the counts the
/// plan's dry run gives to the test output. Writes nothing.
/// </summary>
public sealed partial class FreeShowDryRun(ITestOutputHelper output)
{
    [FreeShowFact]
    public void IMP_001_IMP_002_dry_run_counts()
    {
        var folder = Environment.GetEnvironmentVariable("CHURCHSLIDES_FREESHOW")!;
        var watch = Stopwatch.StartNew();
        var plain = FreeShowFolder.Read(folder, keepEmphasis: false);
        var elapsed = watch.ElapsedMilliseconds;
        var emphasis = FreeShowFolder.Read(folder, keepEmphasis: true);

        var shows = plain.Shows.Select(f => f.Show).OfType<FreeShowShow>().ToList();
        var slides = shows.SelectMany(s => s.Slides).ToList();
        var metadata = shows.Select(s => s.Metadata).ToList();
        var emphasised = emphasis.Shows.Select(f => f.Show).OfType<FreeShowShow>().SelectMany(s => s.Slides)
            .Count(s => s.Content.Paragraphs.SelectMany(p => p.Inlines).Any(i => i.Format is { Bold: true } or { Italic: true }));

        output.WriteLine($"Read in {elapsed} ms: {plain.Shows.Length} files, {plain.Shows.Count(f => f.Show is null)} can't be read");
        output.WriteLine($"{shows.Count} shows, {shows.Count(s => s.Slides.IsEmpty)} with no slides");
        output.WriteLine($"{slides.Count} slides, {slides.Count(s => s.SkippedByDefault)} skipped by default, " +
                         $"{slides.Count(s => s.Content.ToPlainText().Trim().Length == 0)} with no text, {emphasised} with bold or italic, " +
                         $"{DroppedItems(folder)} that also held pictures or timers");
        output.WriteLine($"{shows.Count(s => s.Slides.Any(x => Numbered().IsMatch(x.Label)))} shows with numbered titles");
        output.WriteLine($"{metadata.Count(m => m?.Authors is not null)} with authors, {metadata.Count(m => m?.CcliSongNumber is not null)} with a CCLI number, " +
                         $"{metadata.Count(m => m?.IsPublicDomain == true)} Public Domain, {metadata.Count(m => m?.Copyright is not null)} with another copyright text");
        output.WriteLine($"{slides.Count(s => s.LabelColor is not null)} Slide title colors chosen");
        output.WriteLine("Categories (Tags): " + string.Join(", ", plain.CategoryNames.Select(c => $"{c} {shows.Count(s => s.CategoryName == c)}")));
    }

    /// <summary>Slides (as played, children and repeats included) holding a picture or Timer item, which the import drops.</summary>
    private static int DroppedItems(string folder)
    {
        var shows = Directory.Exists(Path.Combine(folder, "Shows")) ? Path.Combine(folder, "Shows") : folder;
        var count = 0;
        foreach (var path in Directory.EnumerateFiles(shows, "*.show"))
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                var show = document.RootElement[1];
                var slides = show.GetProperty("slides");
                var layout = show.GetProperty("layouts").EnumerateObject().First().Value;
                if (show.TryGetProperty("settings", out var settings) && settings.TryGetProperty("activeLayout", out var active)
                    && active.GetString() is { } key && show.GetProperty("layouts").TryGetProperty(key, out var chosen))
                    layout = chosen;
                foreach (var entry in layout.GetProperty("slides").EnumerateArray())
                {
                    if (!slides.TryGetProperty(entry.GetProperty("id").GetString()!, out var slide)) continue;
                    var ids = new[] { slide }.Concat(slide.TryGetProperty("children", out var c) ? c.EnumerateArray()
                        .Select(id => slides.TryGetProperty(id.GetString()!, out var child) ? child : default)
                        .Where(child => child.ValueKind == JsonValueKind.Object) : []);
                    count += ids.Count(s => s.TryGetProperty("items", out var items) && items.EnumerateArray()
                        .Any(i => i.TryGetProperty("type", out var t) && t.GetString() is "media" or "timer"));
                }
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
            {
            }
        }
        return count;
    }

    [GeneratedRegex(@"^(Verse|Chorus|Pre-Chorus|Bridge|Tag|Intro|Outro|Break) \d+$")]
    private static partial Regex Numbered();
}
