using ChurchSlides.Domain.Model;

namespace ChurchSlides.Domain;

/// <summary>
/// Every media file a Library object uses: backgrounds, Picture Boxes, audio and the logo, including the Shows inside a
/// Service's Show Copies and Scripture Items (LIB-012, C10.6 decision 1).
/// </summary>
public static class MediaReferences
{
    public static IEnumerable<LibraryRelativePath> Of(Show show)
    {
        foreach (var slide in show.Slides)
        {
            if (slide.BackgroundOverride?.MediaPath is { } background) yield return background;
            foreach (var picture in slide.PictureBoxes) yield return picture.MediaPath;
        }
        if (show.Audio is { } audio) yield return audio.MediaPath;
    }

    public static IEnumerable<LibraryRelativePath> Of(Template template)
    {
        if (template.Background.MediaPath is { } background) yield return background;
        foreach (var picture in template.PictureBoxes) yield return picture.MediaPath;
    }

    public static IEnumerable<LibraryRelativePath> Of(Service service) => OfItems(service.Items);

    public static IEnumerable<LibraryRelativePath> Of(ServiceTemplate template) => OfItems(template.Items);

    public static IEnumerable<LibraryRelativePath> Of(LibrarySettings settings) =>
        settings.LogoPath is { } logo ? [logo] : [];

    private static IEnumerable<LibraryRelativePath> OfItems(IEnumerable<ServiceItem> items) =>
        items.SelectMany(item => item switch
        {
            ShowCopyItem copy => Of(copy.LocalShow),
            ScriptureItem { Generated: { } generated } => Of(generated),
            _ => [],
        });
}

/// <summary>The used media paths, matched ignoring case as Windows does (forward slashes already, LIB-003).</summary>
public sealed class UsedMedia
{
    private readonly HashSet<string> _paths = new(StringComparer.OrdinalIgnoreCase);

    public void AddRange(IEnumerable<LibraryRelativePath> paths)
    {
        foreach (var path in paths) _paths.Add(path.Value);
    }

    public bool Contains(LibraryRelativePath path) => _paths.Contains(path.Value);
}
