using ChurchSlides.Domain.Model;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine;

/// <summary>The Library settings as read from library.json, with the stamp to hand back on save (LIB-006).</summary>
/// <param name="Stamp">Null when the Library has no library.json yet.</param>
public sealed record SettingsSnapshot(LibrarySettings Settings, FileStamp? Stamp);

/// <summary>What <see cref="SettingsOperations.Save"/> did.</summary>
public abstract record SettingsResult
{
    private SettingsResult()
    {
    }

    /// <summary>Saved. <see cref="Stamp"/> is the file's new stamp, for the next save from the same form.</summary>
    public sealed record Done(FileStamp? Stamp) : SettingsResult;

    /// <summary>Another computer changed library.json since it was loaded (LIB-006, C2.6 decision 7). Nothing was written.</summary>
    public sealed record ChangedElsewhere : SettingsResult;

    public sealed record Failed(string Message) : SettingsResult;
}

/// <summary>
/// The Settings window's Library tab (C2.6 decisions 7 and 8). A save checks the stamp from when the form was loaded,
/// then goes into the <see cref="LoadedLibrary"/> and is reported to <c>onChanged</c> as our own, as
/// <see cref="CatalogOperations"/> does. Use on the UI thread.
/// </summary>
public sealed class SettingsOperations(ILibrary library, LoadedLibrary loaded, Action<LibraryChanges> onChanged)
{
    /// <summary>Reads library.json fresh. A file that can't be read gives what is in memory, with the file's stamp.</summary>
    public SettingsSnapshot Load()
    {
        var file = library.Settings.Load();
        return new(file.Result.Value ?? loaded.Settings, file.Stamp);
    }

    public SettingsResult Save(LibrarySettings settings, FileStamp? stamp)
    {
        var result = library.Settings.Save(settings, stamp);
        if (result.Outcome == SaveOutcome.Conflict) return new SettingsResult.ChangedElsewhere();
        if (!result.Succeeded)
            return new SettingsResult.Failed(result.Problems is { Count: > 0 } problems
                ? string.Join(" ", problems)
                : result.Error ?? result.Outcome.ToString());

        loaded.PutSettings(settings);
        onChanged(LibraryChanges.OwnSettings());
        return new SettingsResult.Done(result.Stamp);
    }
}
