namespace ChurchSlides.Storage.Local;

/// <summary>
/// The startup sweep of a disk cache folder (PLT-005, C9.2 decision 3): over its cap, the oldest-written files go until
/// the folder is under half the cap. A file in use or failing to delete is skipped with one log line; a deleted copy is
/// simply made again when needed. Never throws.
/// </summary>
public static class CacheSweep
{
    /// <summary>Sweeps <paramref name="folder"/> and its subfolders. Returns how many files were deleted.</summary>
    public static int Run(string folder, long capBytes, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        List<FileInfo> files;
        try
        {
            if (!Directory.Exists(folder))
                return 0;
            files = [.. new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).OrderBy(f => f.LastWriteTimeUtc)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log($"Cache sweep: couldn't read {folder} ({e.Message}).");
            return 0;
        }

        var before = files.Sum(f => f.Length);
        if (before <= capBytes)
            return 0;
        var total = before;
        var deleted = 0;
        foreach (var file in files)
        {
            if (total <= capBytes / 2)
                break;
            var length = file.Length; // read before Delete, which clears the FileInfo's cached state
            try
            {
                file.Delete();
                total -= length;
                deleted++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                log($"Cache sweep: skipped {file.FullName} ({e.Message}).");
            }
        }
        log($"Cache sweep: deleted {deleted} files from {folder}, {before >> 20} MB to {total >> 20} MB.");
        return deleted;
    }
}
