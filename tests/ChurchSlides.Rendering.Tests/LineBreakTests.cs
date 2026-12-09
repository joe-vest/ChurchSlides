using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Text;
using static ChurchSlides.Rendering.Tests.Models;

namespace ChurchSlides.Rendering.Tests;

/// <summary>Line breaks within a paragraph and multi-line Variable values in the renderer (C3.2a: SLD-021b, VAR-010, SLD-028).</summary>
public class LineBreakTests
{
    private static readonly PixelSize Canvas = new(1440, 900);
    private static readonly RectRelative Area = new(0.1, 0.1, 0.8, 0.8);

    private static LaidOutBox Lay(RenderTextBox box) => Sta.Run(() => TextLayout.Layout(box, Canvas));

    /// <summary>A one-slide Show with one box of <paramref name="inlines"/>, resolved against a Service with these values.</summary>
    private static RenderTextBox Resolved(RectRelative geometry, Inline[] inlines, params Variable[] values)
    {
        var templateId = new Id<Template>(Guid.NewGuid());
        var template = new Template
        {
            Id = templateId,
            Name = "T",
            Background = Solid("#000000"),
            Boxes = [new TemplateBox { Name = "body", Geometry = geometry, Defaults = new TextDefaults { FontSizeRelative = 0.07 } }],
        };
        var slide = new Slide
        {
            Id = Id<Slide>.New(),
            Label = "",
            TextBoxes = [new SlideTextBox { Id = Id<SlideTextBox>.New(), TemplateBoxName = "body", Content = new RichText { Paragraphs = [new Paragraph { Inlines = [.. inlines] }] } }],
        };
        var show = new Show { Id = Id<Show>.New(), Title = "S", Kind = ShowKind.Presentation, CategoryId = Id<Category>.New(), Slides = [slide] };
        var service = new Service { Id = Id<Service>.New(), Name = "Sunday", Date = new DateOnly(2026, 12, 6), Variables = [.. values] };
        var context = new ResolutionContext
        {
            Templates = new TemplateSet([template], [], templateId),
            Library = new LibrarySettings(),
            Show = show,
            Service = service,
        };
        return SlideResolver.Resolve(slide, context).TextBoxes.Single(b => !b.IsCopyright);
    }

    private static TokenRun Var(string name, RunFormat? format = null) => new() { Token = new VariableToken { Name = name }, Format = format };

    [Fact]
    public void SLD_025a_SLD_026_an_outline_leaves_line_breaks_and_overflow_unchanged()
    {
        var paragraphs = Lines(Verse + " and more words so the lines wrap\nOne more line to overflow\nand another", Style(0.09));
        var plain = Lay(Box(Area, paragraphs, markerStyle: Style(0.09)));
        var outlined = Lay(Box(Area, paragraphs, markerStyle: Style(0.09), outline: new Outline("#000000", 0.008)));

        Assert.True(plain.Overflows);
        Assert.Equal(plain.Overflows, outlined.Overflows);
        Assert.Equal(plain.Width, outlined.Width, 6);
        Assert.Equal(plain.Height, outlined.Height, 6);
        Assert.Equal(plain.Paragraphs.Select(p => p.Origin), outlined.Paragraphs.Select(p => p.Origin));
        Assert.Equal(plain.Paragraphs.Select(p => p.Text.Height), outlined.Paragraphs.Select(p => p.Text.Height));
    }

    [Fact]
    public void VAR_010_a_multi_line_value_breaks_lines_within_the_tokens_paragraph_with_its_formatting()
    {
        var oneLine = Lay(Resolved(Area, [Var("answer", new RunFormat { Bold = true })], new Variable { Name = "answer", Value = "That I" }));
        var threeLines = Resolved(Area, [Var("answer", new RunFormat { Bold = true })], new Variable { Name = "answer", Value = "That I\nam not\nmy own" });

        var laid = Lay(threeLines);

        var paragraph = Assert.Single(laid.Paragraphs);
        Assert.Equal(3 * oneLine.Height, laid.Height, 1);
        Assert.True(Assert.IsType<RenderTextRun>(Assert.Single(threeLines.Paragraphs[0].Runs)).Style.Bold);
        Assert.Null(paragraph.Marker);
    }

    [Fact]
    public void SLD_021b_a_line_break_in_a_bullet_keeps_one_marker()
    {
        var one = Lay(Box(Area, [Item(1, "•", "first line")], HorizontalAlign.Left));
        var laid = Lay(Box(Area, [Item(1, "•", "first line\nsecond line")], HorizontalAlign.Left));

        var paragraph = Assert.Single(laid.Paragraphs);
        Assert.NotNull(paragraph.Marker);
        Assert.Equal(2 * one.Height, laid.Height, 1);
        var onFirstLine = one.Paragraphs[0].MarkerOrigin.Y - one.Paragraphs[0].Origin.Y;
        Assert.Equal(onFirstLine, paragraph.MarkerOrigin.Y - paragraph.Origin.Y, 3);
    }

    [Fact]
    public void SLD_028_a_long_value_overflows_its_box()
    {
        var shallow = new RectRelative(0.1, 0.1, 0.8, 0.2); // 180 px: two lines of 0.07 fit, three don't

        Assert.False(Lay(Resolved(shallow, [Var("answer")], new Variable { Name = "answer", Value = "one\ntwo" })).Overflows);
        Assert.True(Lay(Resolved(shallow, [Var("answer")], new Variable { Name = "answer", Value = "one\ntwo\nthree" })).Overflows);
    }
}
