using System.Globalization;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Rendering;

namespace ChurchSlides.App;

/// <summary>
/// The app.log line for one Output pre-render, so the shadow's and outline's cost can be read on the church PC
/// (SLD-025, SLD-025a, PLT-002): "Pre-render 48 ms at 1440x900, with shadow, with outline".
/// </summary>
public static class PreRenderLog
{
    public static string Line(RenderModel model, TimeSpan time, PixelSize size) => string.Create(CultureInfo.InvariantCulture,
        $"Pre-render {time.TotalMilliseconds:F0} ms at {size.Width}x{size.Height}"
        + $"{(model.TextBoxes.Any(b => b.Shadow is not null) ? ", with shadow" : "")}"
        + $"{(model.TextBoxes.Any(b => b.Outline is not null) ? ", with outline" : "")}");
}
