using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Scripture.Zefania;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine.Scripture;

/// <summary>What <see cref="BibleImport.Import"/> did: the saved Bible, or an error and nothing left behind.</summary>
public sealed record BibleImportResult(Bible? Bible, string? Error);

/// <summary>
/// Brings a Zefania XML file into the Library (SCR-001, SCR-004, SCR-005, C7.1 decision 9). The dialog is C7.2's.
/// </summary>
public static class BibleImport
{
    /// <summary>The file's <c>biblename</c>, offered as the display name (SCR-004). Null when it has none.</summary>
    public static string? DefaultName(string sourcePath) => ZefaniaReader.ReadName(sourcePath);

    /// <summary>
    /// Checks the name and abbreviation, then reads the file once while building its cache under a new Id (so a file
    /// that isn't a Bible copies nothing), then copies it to <c>bibles/{id}.xml</c> and saves <c>bibles/{id}.json</c>.
    /// The cache's hash is the file's, so it fits the copy. On a later failure what was written is removed.
    /// </summary>
    public static BibleImportResult Import(ILibrary library, string cacheFolder, string sourcePath, string name, string abbreviation)
    {
        var bible = new Bible { Id = Id<Bible>.New(), Name = name.Trim(), Abbreviation = abbreviation.Trim() };
        var problems = SaveValidation.Validate(bible);
        if (problems.Count > 0) return Failed(string.Join(" ", problems));
        if (!File.Exists(sourcePath)) return Failed($"The file {Path.GetFileName(sourcePath)} can't be found.");

        var id = bible.Id.ToString();
        var cache = BibleCache.Open(cacheFolder, id, sourcePath);
        if (cache.Error is { } error) return Failed(error);

        var xmlPath = BibleFiles.XmlPath(library.Layout, bible.Id);
        try
        {
            BibleFiles.CopyIn(library.Layout, sourcePath, bible.Id);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Clean(cacheFolder, id, xmlPath);
            return Failed($"The file can't be copied into the Library: {ex.Message}");
        }

        var saved = library.Bibles.Save(bible, expected: null);
        if (saved.Succeeded) return new(bible, null);

        Clean(cacheFolder, id, xmlPath);
        return Failed(saved.Problems is { Count: > 0 } p ? string.Join(" ", p) : saved.Error ?? saved.Outcome.ToString());
    }

    private static BibleImportResult Failed(string error) => new(null, error);

    private static void Clean(string cacheFolder, string id, string xmlPath)
    {
        foreach (var path in new[] { xmlPath, xmlPath + ".copying", BibleCache.IndexPath(cacheFolder, id), BibleCache.VersesPath(cacheFolder, id) })
        {
            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
