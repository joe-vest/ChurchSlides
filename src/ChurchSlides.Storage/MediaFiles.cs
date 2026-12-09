using ChurchSlides.Domain;

namespace ChurchSlides.Storage;

/// <summary>Which media folder an imported file goes into. (The Domain's <c>MediaKind</c> is a background's kind.)</summary>
public enum MediaFileKind { Image, Audio }

/// <summary>What <see cref="MediaFiles.Import"/> did: a Library-relative path, or an error and no file.</summary>
public sealed record MediaImport(LibraryRelativePath? Path, string? Error);

/// <summary>A file under <c>media/</c>: its Library-relative path and size (LIB-012).</summary>
public sealed record MediaFileInfo(LibraryRelativePath Path, long Bytes);

/// <summary>
/// Brings a chosen file into the Library so settings and Templates only ever hold relative paths (LIB-003, C2.6
/// decision 6). Shared by the logo setting, Template backgrounds (C3.1) and audio (C4.x).
/// </summary>
public static class MediaFiles
{
    /// <summary>
    /// A file already inside the Library is used where it is. Otherwise it is copied into <c>media/images/</c> or
    /// <c>media/audio/</c>: a file there with the same name and content is reused, and other content gets
    /// <c>name-2.ext</c>, <c>name-3.ext</c> and so on (not "(2)", which reads as a sync conflict copy, LIB-009).
    /// </summary>
    public static MediaImport Import(LibraryLayout layout, string sourcePath, MediaFileKind kind)
    {
        try
        {
            var source = Path.GetFullPath(sourcePath);
            if (!File.Exists(source)) return new(null, $"The file {Path.GetFileName(source)} can't be found.");

            var rootWithSlash = Path.TrimEndingDirectorySeparator(layout.Root) + Path.DirectorySeparatorChar;
            if (source.StartsWith(rootWithSlash, StringComparison.OrdinalIgnoreCase))
                return Relative(Path.GetRelativePath(layout.Root, source));

            var folderName = kind == MediaFileKind.Image ? "images" : "audio";
            var folder = Path.Combine(layout.MediaFolder, folderName);
            Directory.CreateDirectory(folder);
            var name = Path.GetFileNameWithoutExtension(source);
            var extension = Path.GetExtension(source);
            for (var n = 1; ; n++)
            {
                var fileName = n == 1 ? name + extension : $"{name}-{n}{extension}";
                var target = Path.Combine(folder, fileName);
                if (File.Exists(target))
                {
                    if (SameContent(source, target)) return Relative($"media/{folderName}/{fileName}");
                    continue;
                }

                var temp = target + ".copying";
                File.Copy(source, temp, overwrite: true);
                File.Move(temp, target);
                return Relative($"media/{folderName}/{fileName}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(null, $"The file can't be copied into the Library: {e.Message}");
        }
    }

    /// <summary>
    /// Every file under <c>media/</c>, in any subfolder, sorted by path, for cleaning up unused media (C10.6 decision 4).
    /// Hidden and system files and folders and names starting with <c>.</c> are left out (sync tools' own files,
    /// <c>desktop.ini</c>, <c>Thumbs.db</c>). An absent folder gives an empty list.
    /// </summary>
    public static IReadOnlyList<MediaFileInfo> List(LibraryLayout layout)
    {
        if (!Directory.Exists(layout.MediaFolder)) return [];

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };
        var files = new List<MediaFileInfo>();
        foreach (var file in new DirectoryInfo(layout.MediaFolder).EnumerateFiles("*", options))
        {
            var relative = Path.GetRelativePath(layout.Root, file.FullName).Replace('\\', '/');
            if (relative.Split('/').Any(segment => segment.StartsWith('.'))) continue;
            if (LibraryRelativePath.TryCreate(relative, out var path)) files.Add(new(path, file.Length));
        }
        return [.. files.OrderBy(f => f.Path.Value, StringComparer.OrdinalIgnoreCase)];
    }

    private static MediaImport Relative(string path) =>
        LibraryRelativePath.TryCreate(path, out var relative)
            ? new(relative, null)
            : new(null, $"The file name {path} can't be used in the Library.");

    private static bool SameContent(string a, string b)
    {
        if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
        return File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));
    }
}
