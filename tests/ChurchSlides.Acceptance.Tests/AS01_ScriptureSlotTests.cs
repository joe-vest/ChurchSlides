using System.Globalization;
using System.Text.RegularExpressions;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.Acceptance.Tests;

/// <summary>
/// AS-01's Scripture step on the sample Library (C7.2 decision 13): the "Scripture reading" slot of a Service made from
/// "Sunday Morning" is filled with <c>Rom 8:28-39</c> from the sample KJV. A fake measure stands in for the App's: the
/// verse box holds 250 characters.
/// </summary>
public sealed partial class AS01_ScriptureSlotTests : IDisposable
{
    private const int Capacity = 250;

    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesAcceptance", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static IEnumerable<Id<SlideTextBox>?> Overflowing(RenderModel model) =>
        model.TextBoxes.Where(b => b.Geometry.Height > 0.3 && Text(b).Length > Capacity).Select(b => b.SourceId);

    private static string Text(RenderTextBox box) =>
        string.Concat(box.Paragraphs.SelectMany(p => p.Runs).OfType<RenderTextRun>().Select(r => r.Text));

    [GeneratedRegex(@"^Romans 8:(\d+)(?:–(\d+))? \(KJV\)$")]
    private static partial Regex ReferenceLine();

    [Fact]
    public void AS_01_SCR_017_SCR_021_the_sample_slot_filled_with_Romans_8_gives_fitting_slides_covering_28_to_39_in_order()
    {
        var library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(library));
        var loaded = LoadedLibrary.Load(library);
        var template = loaded.FindServiceTemplate(SampleLibrary.ServiceTemplateId)!;
        var slot = template.Items.OfType<ScriptureItem>().Single();
        var sources = ScriptureSources.For(loaded, library.Layout, Path.Combine(root, "cache"), Overflowing);

        // Empty, the slot is a Placeholder that Next passes over (SCR-021).
        var empty = new Service { Id = Id<Service>.New(), Name = "Sunday", Items = [slot] };
        Assert.Equal(SequenceItemStatus.UnfilledPlaceholder, ServiceSequence.Build(empty, loaded.FindShow).Items[0].Status);

        var edit = ScriptureItems.SetReference(slot, "Rom 8:28-39", sources);

        Assert.Null(edit.Error);
        Assert.False(edit.NoReferenceBox);
        var show = edit.Item.Generated!;
        Assert.Equal("Romans 8:28–39", show.Title);
        Assert.True(show.Slides.Length > 1);

        var context = new ResolutionContext { Templates = loaded.TemplateSet, Library = loaded.Settings, Show = show };
        var covered = new List<int>();
        foreach (var slide in show.Slides)
        {
            var model = SlideResolver.Resolve(slide, context);
            Assert.Empty(Overflowing(model));
            var line = ReferenceLine().Match(Text(model.TextBoxes.Single(b => b.Geometry.Height < 0.3 && !b.IsCopyright)));
            Assert.True(line.Success);
            var first = int.Parse(line.Groups[1].Value, CultureInfo.InvariantCulture);
            var last = line.Groups[2].Success ? int.Parse(line.Groups[2].Value, CultureInfo.InvariantCulture) : first;
            covered.AddRange(Enumerable.Range(first, last - first + 1).Where(v => covered.Count == 0 || v > covered[^1]));
        }
        Assert.Equal(Enumerable.Range(28, 12), covered);
    }
}
