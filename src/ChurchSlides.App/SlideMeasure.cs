using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// The one text measure behind the overflow mark (SLD-028), the pre-service check (C6.2 decision 1) and Scripture's
/// split to fit (C7.2 decision 8): <see cref="TextLayout"/> at 1080 lines on the Library's canvas.
/// </summary>
public static class SlideMeasure
{
    /// <summary>The Text Boxes of a resolved slide whose text doesn't fit. Runs on the calling thread.</summary>
    public static Func<RenderModel, IEnumerable<Id<SlideTextBox>?>> Overflowing(CanvasAspect aspect)
    {
        var canvas = Placement.CanvasSize(new PixelSize(1920, 1080), aspect);
        return model => model.TextBoxes.Where(box => TextLayout.Layout(box, canvas).Overflows).Select(box => box.SourceId);
    }
}
