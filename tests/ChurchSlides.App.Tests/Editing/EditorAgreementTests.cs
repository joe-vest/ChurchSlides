using System.Windows;
using ChurchSlides.Rendering.Tests;
using static ChurchSlides.App.Tests.Editing.EditorSamples;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The editor breaks lines where the Output's renderer does (SLD-026, C2.3 decision 4, S3-b).</summary>
public class EditorAgreementTests
{
    private static Size BoxOf(double canvasHeight) => new(Math.Round(canvasHeight * 16 / 9 * 0.8), Math.Round(canvasHeight * 0.7));

    [Fact]
    public void SLD_026_the_nine_samples_break_lines_like_the_renderer_at_three_sizes_and_two_scales() => Sta.Run(() =>
    {
        using var host = new EditorHost();
        foreach (var canvasHeight in new[] { 360.0, 540 })
        {
            foreach (var fontSize in new[] { 0.045, 0.065, 0.09 })
            {
                foreach (var sample in All)
                {
                    var defaults = sample.Defaults with { FontSizeRelative = fontSize };
                    host.Load(sample.Text, defaults, PlainBox, BoxOf(canvasHeight), canvasHeight);
                    var renderer = EditorHost.RendererLineStarts(sample.Text, defaults, PlainBox, BoxOf(canvasHeight), canvasHeight);
                    Assert.True(renderer.SequenceEqual(host.EditorLineStarts()),
                        $"{sample.Name} at {fontSize} on a {canvasHeight}-line canvas: renderer {string.Join(",", renderer)}, editor {string.Join(",", host.EditorLineStarts())}");
                }
            }
        }
    });

    [Fact]
    public void SLD_026_at_least_97_of_100_random_hymn_lines_break_like_the_renderer() => Sta.Run(() =>
    {
        using var host = new EditorHost();
        foreach (var fontSize in new[] { 0.065, 0.09 })
        {
            var same = 0;
            for (var seed = 1; seed <= 100; seed++)
            {
                var text = RandomLyric(seed);
                var defaults = All[0].Defaults with { FontSizeRelative = fontSize };
                host.Load(text, defaults, PlainBox, BoxOf(540), 540);
                if (host.EditorLineStarts().SequenceEqual(EditorHost.RendererLineStarts(text, defaults, PlainBox, BoxOf(540), 540))) same++;
            }
            Assert.True(same >= 97, $"size {fontSize}: {same} of 100 agree");
        }
    });
}
