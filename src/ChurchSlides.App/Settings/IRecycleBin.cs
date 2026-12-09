namespace ChurchSlides.App.Settings;

/// <summary>Moves files to the Windows Recycle Bin, so nothing the clean-up takes is gone for good (LIB-012, C10.6 decision 7).</summary>
public interface IRecycleBin
{
    /// <summary>
    /// Only a fixed local drive has a Recycle Bin; network and removable drives delete outright, so the clean-up won't
    /// move from them (decision 8).
    /// </summary>
    bool IsAvailableFor(string folder);

    /// <summary>Null when moved; otherwise why not.</summary>
    string? Move(string fullPath);
}

/// <summary>The shell's delete with undo (<c>SHFileOperation</c>, <c>FOF_ALLOWUNDO</c>). Windows asks before anything would be deleted outright.</summary>
public sealed class ShellRecycleBin : IRecycleBin
{
    public bool IsAvailableFor(string folder)
    {
        try
        {
            return Path.GetPathRoot(Path.GetFullPath(folder)) is { Length: > 0 } root && new DriveInfo(root).DriveType == DriveType.Fixed;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public string? Move(string fullPath)
    {
        if (!File.Exists(fullPath)) return "The file is no longer there.";
        var result = Native.RecycleFile(fullPath, out var aborted);
        if (result != 0) return $"Windows couldn't move it (error 0x{result:X}).";
        if (aborted) return "Cancelled.";
        return File.Exists(fullPath) ? "Windows didn't move it." : null;
    }
}
