using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Storage;

/// <summary>A Bible's original Zefania file in the Library, <c>bibles/{id}.xml</c> (SCR-001, C7.1 decision 1). Never rewritten.</summary>
public static class BibleFiles
{
    public static string XmlPath(LibraryLayout layout, Id<Bible> id) => Path.Combine(layout.BiblesFolder, id + ".xml");

    /// <summary>
    /// Copies <paramref name="sourcePath"/> to <c>bibles/{id}.xml</c> under a <c>.copying</c> name first, so a
    /// half-copied file is never seen under its real name, and returns the full path. Throws on I/O errors.
    /// </summary>
    public static string CopyIn(LibraryLayout layout, string sourcePath, Id<Bible> id)
    {
        Directory.CreateDirectory(layout.BiblesFolder);
        var target = XmlPath(layout, id);
        var temp = target + ".copying";
        File.Copy(sourcePath, temp, overwrite: true);
        File.Move(temp, target);
        return target;
    }
}
