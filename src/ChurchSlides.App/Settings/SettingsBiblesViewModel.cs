using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Settings;

/// <summary>A Bible in Settings ▸ Bibles.</summary>
public sealed record SettingsBibleRow(Id<Bible> Id, string Name, string Abbreviation);

/// <summary>What the operator typed in the Bible dialog.</summary>
public sealed record BibleNames(string Name, string Abbreviation);

/// <summary>
/// Settings ▸ Bibles (C7.2b; SCR-001, SCR-004, SCR-005): the Library's Bibles by name. Import… picks a Zefania XML file,
/// offers its own name and an abbreviation made from it, and copies it into the Library once its cache is built (C7.1
/// decision 9). Edit… renames the selected one. Both save at once for every computer, outside the window's Save, as
/// they copy files. Use on the UI thread.
/// </summary>
public sealed class SettingsBiblesViewModel : ObservableObject
{
    private readonly LoadedLibrary loaded;
    private readonly ILibrary library;
    private readonly string cacheFolder;
    private readonly ISettingsPrompts prompts;
    private readonly Action<LibraryChanges> applied;
    private IReadOnlyList<SettingsBibleRow> rows = [];
    private SettingsBibleRow? selected;

    /// <param name="cacheFolder">This computer's Bible cache, built on import (SCR-005).</param>
    /// <param name="applied">Takes our own change after the Bible is in <paramref name="loaded"/>.</param>
    public SettingsBiblesViewModel(LoadedLibrary loaded, ILibrary library, string cacheFolder, ISettingsPrompts prompts, Action<LibraryChanges> applied)
    {
        this.loaded = loaded;
        this.library = library;
        this.cacheFolder = cacheFolder;
        this.prompts = prompts;
        this.applied = applied;
        Refresh();
    }

    public IReadOnlyList<SettingsBibleRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    public SettingsBibleRow? Selected
    {
        get => selected;
        set
        {
            if (SetProperty(ref selected, value)) OnPropertyChanged(nameof(HasSelected));
        }
    }

    public bool HasSelected => selected is not null;

    /// <summary>
    /// The abbreviation offered for <paramref name="name"/> (SCR-004): the name itself when it is one short word, else
    /// the initials of its capitalised words ("English Standard Version" → "ESV"), else the name cut to fit.
    /// </summary>
    public static string Abbreviate(string name)
    {
        name = name.Trim();
        if (name.Length <= Bible.MaxAbbreviationLength && !name.Contains(' ', StringComparison.Ordinal)) return name;
        var initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => char.IsUpper(w[0])).Select(w => w[0]));
        if (initials.Length >= 2) return initials[..Math.Min(initials.Length, Bible.MaxAbbreviationLength)];
        return name[..Math.Min(name.Length, Bible.MaxAbbreviationLength)].TrimEnd();
    }

    /// <summary>Import…: a file, then its name and abbreviation; a file that isn't a Bible is refused with the reason.</summary>
    public void Import()
    {
        if (prompts.ChooseBibleFile() is not { } path) return;
        var name = BibleImport.DefaultName(path) ?? Path.GetFileNameWithoutExtension(path);
        if (prompts.AskBibleNames("Import Bible", name, Abbreviate(name)) is not { } names) return;

        var result = BibleImport.Import(library, cacheFolder, path, names.Name, names.Abbreviation);
        if (result.Bible is not { } bible)
        {
            prompts.ShowError(result.Error ?? "The Bible can't be imported.");
            return;
        }
        Put(bible);
    }

    /// <summary>Edit…: the selected Bible's name and abbreviation.</summary>
    public void Edit()
    {
        if (selected is null || loaded.FindBible(selected.Id) is not { } bible) return;
        if (prompts.AskBibleNames("Edit Bible", bible.Name, bible.Abbreviation) is not { } names) return;

        var changed = bible with { Name = names.Name.Trim(), Abbreviation = names.Abbreviation.Trim() };
        var saved = library.Bibles.Save(changed, library.Bibles.Load(bible.Id)?.Stamp);
        if (!saved.Succeeded)
        {
            prompts.ShowError(saved.Problems is { Count: > 0 } problems ? string.Join(" ", problems) : saved.Error ?? saved.Outcome.ToString());
            return;
        }
        Put(changed);
    }

    /// <summary>The Library's Bibles changed (here or elsewhere): the rows again, keeping the selection.</summary>
    internal void Refresh()
    {
        Rows = [.. loaded.Bibles.Select(b => new SettingsBibleRow(b.Id, b.Name, b.Abbreviation))];
        Selected = rows.FirstOrDefault(r => r.Id == selected?.Id);
    }

    private void Put(Bible bible)
    {
        loaded.Put(bible);
        applied(LibraryChanges.OwnBibles());
        Refresh();
        Selected = rows.First(r => r.Id == bible.Id);
    }
}
