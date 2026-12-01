using System.Diagnostics;
using System.Windows.Media.Imaging;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Rendering;

/// <summary>
/// Holds the rendered current, next and previous slides, so showing one is a bitmap swap (ARCH
/// 7.2, PLT-006). One window per output size and canvas aspect: make a new one when either
/// changes. Held renders are keyed by <see cref="RenderModel"/> reference, because a refreshed
/// model is a new object. Call from one thread (the UI thread); rendering runs on the render thread.
/// </summary>
/// <param name="timed">Told each render's time, on the render thread (the log's pre-render line, SLD-025).</param>
public sealed class PreRenderWindow(RenderThread thread, ImageCache images, PixelSize output, CanvasAspect aspect, Action<RenderModel, TimeSpan>? timed = null)
{
    private readonly Dictionary<RenderModel, Task<RenderedSlide>> held = new(ReferenceEqualityComparer.Instance);

    public PixelSize Output => output;

    public CanvasAspect Aspect => aspect;

    public int HeldCount => held.Count;

    public bool Holds(RenderModel model) => held.ContainsKey(model);

    /// <summary>A held render, or a new one (also held until the next <see cref="Keep"/>), for an unpredicted jump (LIVE-008).</summary>
    public Task<RenderedSlide> GetAsync(RenderModel model)
    {
        if (held.TryGetValue(model, out var task) && !task.IsFaulted)
            return task;
        task = RenderAsync(thread, images, model, output, aspect, timed);
        held[model] = task;
        return task;
    }

    /// <summary>Starts rendering any of these not yet held and drops everything else. Nulls (no next or previous slide) are skipped.</summary>
    public void Keep(params RenderModel?[] models)
    {
        var keep = new HashSet<RenderModel>(models.OfType<RenderModel>(), ReferenceEqualityComparer.Instance);
        foreach (var model in held.Keys.Where(m => !keep.Contains(m)).ToList())
            held.Remove(model);
        foreach (var model in keep)
            GetAsync(model);
    }

    /// <summary>Loads the background through the image cache at canvas size, then renders on the render thread.</summary>
    internal static async Task<RenderedSlide> RenderAsync(
        RenderThread thread, ImageCache images, RenderModel model, PixelSize output, CanvasAspect aspect, Action<RenderModel, TimeSpan>? timed = null)
    {
        BitmapSource? background = null;
        if (model.Background is { Kind: MediaKind.Image, MediaPath: { } path })
            background = (await images.GetAsync(path, Placement.CanvasSize(output, aspect)).ConfigureAwait(false)).Image;
        return await thread.InvokeAsync(() =>
        {
            var started = Stopwatch.GetTimestamp();
            var slide = SlideRenderer.Render(model, output, aspect, background);
            timed?.Invoke(model, Stopwatch.GetElapsedTime(started));
            return slide;
        }).ConfigureAwait(false);
    }
}
