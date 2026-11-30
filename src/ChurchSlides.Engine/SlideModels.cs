using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;

namespace ChurchSlides.Engine;

/// <summary>
/// Resolved slides of the presented Service, cached per Service and slide (ARCH 5.1). Any Library change clears the
/// whole cache (the simpler of ARCH 5.1's options, C2.2 decision 11): resolving is cheap, rendering is not.
/// Not thread-safe: use on the UI thread.
/// </summary>
public sealed class SlideModels(LoadedLibrary library)
{
    private readonly Dictionary<(Id<Service>, SlideRef), RenderModel> _cache = [];

    /// <summary>The slide's model, or null when the slide isn't in the state's sequence (SVC-026).</summary>
    public RenderModel? For(PresentationState state, SlideRef slide)
    {
        var key = (state.Service.Id, slide);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        var item = state.Sequence.Items.FirstOrDefault(i => i.ItemId == slide.ItemId);
        if (item?.Show is not { } show || show.Slides.FirstOrDefault(s => s.Id == slide.SlideId) is not { } found)
            return null;

        var serviceItem = state.Service.Items.FirstOrDefault(i => i.Id == slide.ItemId);
        var model = SlideResolver.Resolve(found, new ResolutionContext
        {
            Templates = library.TemplateSet,
            Library = library.Settings,
            Show = show,
            Service = state.Service,
            Position = SlidePosition.For(show, found, serviceItem),
        });
        _cache[key] = model;
        return model;
    }

    public void Clear() => _cache.Clear();
}
