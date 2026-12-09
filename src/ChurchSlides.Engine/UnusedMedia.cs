using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Engine;

/// <param name="Unused">The files under <c>media/</c> nothing uses, by path. Empty when <paramref name="Unreadable"/> isn't.</param>
/// <param name="Unreadable">Library files (Library-relative) and drafts (<c>draft show/{id}.json</c>) that can't be read.</param>
/// <param name="MediaCount">How many files are under <c>media/</c>.</param>
public sealed record MediaScan(IReadOnlyList<MediaFileInfo> Unused, IReadOnlyList<string> Unreadable, int MediaCount);

/// <summary>
/// Finds the media files nothing uses (LIB-012, C10.6 decisions 2-4). Reads the files fresh, not the loaded Library:
/// every object file (conflict copies and misnamed files too), <c>library.json</c> and every draft on this computer, so
/// unsaved edits keep their files. Any file that can't be read stops the list, since it may use some of the media.
/// </summary>
public static class UnusedMedia
{
    public static MediaScan Find(ILibrary library, IDraftStore drafts)
    {
        var used = new UsedMedia();
        var unreadable = new List<string>();

        void Add<T>(IEnumerable<LoadedFile<T>> files, Func<T, IEnumerable<LibraryRelativePath>> references) where T : class
        {
            foreach (var file in files)
            {
                if (file.Result.Value is { } value) used.AddRange(references(value));
                else unreadable.Add(Path.GetRelativePath(library.Layout.Root, file.Path).Replace('\\', '/'));
            }
        }

        Add(library.Shows.LoadAll(), MediaReferences.Of);
        Add(library.Templates.LoadAll(), MediaReferences.Of);
        Add(library.Services.LoadAll(), MediaReferences.Of);
        Add(library.ServiceTemplates.LoadAll(), MediaReferences.Of);
        Add([library.Settings.Load()], MediaReferences.Of);

        var listing = drafts.List();
        unreadable.AddRange(listing.Problems.Select(problem => "draft " + problem.Split(": ", 2)[0]));
        foreach (var draft in listing.Drafts)
        {
            var references = draft.Kind switch
            {
                DraftKind.Show => Read<Show>(draft.Text, MediaReferences.Of),
                DraftKind.Service => Read<Service>(draft.Text, MediaReferences.Of),
                DraftKind.Template => Read<Template>(draft.Text, MediaReferences.Of),
                DraftKind.ServiceTemplate => Read<ServiceTemplate>(draft.Text, MediaReferences.Of),
                _ => null,
            };
            if (references is not null) used.AddRange(references);
            else unreadable.Add($"draft {draft.Kind.ToString().ToLowerInvariant()}/{draft.Id}.json");
        }

        var media = MediaFiles.List(library.Layout);
        if (unreadable.Count > 0)
            return new([], [.. unreadable.Order(StringComparer.OrdinalIgnoreCase)], media.Count);
        return new([.. media.Where(file => !used.Contains(file.Path))], [], media.Count);
    }

    private static IEnumerable<LibraryRelativePath>? Read<T>(string text, Func<T, IEnumerable<LibraryRelativePath>> references)
        where T : class =>
        VersionedFile.Deserialize<T>(text).Value is { } value ? references(value) : null;
}
