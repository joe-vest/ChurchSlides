using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Settings;

/// <summary>One standard font on Settings ▸ Library, shown in its own font; a font this computer lacks is marked.</summary>
public sealed record SettingsFontRow(string Name, bool IsInstalled)
{
    public const string NotInstalled = " (not installed on this computer)";

    public string Display => IsInstalled ? Name : Name + NotInstalled;
}

/// <summary>
/// Settings ▸ Library ▸ Standard fonts (SLD-021d, C10.9 decisions 4 and 5): the list in order, with Move up, Move down and
/// Remove on the selected font, and Add from the installed fonts not yet listed. Changes go to the form's list through
/// <c>change</c> and are saved with the other Library settings. Use on the UI thread.
/// </summary>
public sealed class SettingsFontsViewModel : ObservableObject
{
    private readonly Func<LibrarySettings> library;
    private readonly Action<LibrarySettings> change;
    private readonly InstalledFonts installed;
    private IReadOnlyList<SettingsFontRow> rows = [];
    private IReadOnlyList<string> choices = [];
    private ImmutableArray<string> shown;
    private string? selectedFont;
    private string? choiceToAdd;

    /// <param name="library">The form's Library settings, with its edited font list.</param>
    /// <param name="change">Takes edited settings; only their font list is used.</param>
    internal SettingsFontsViewModel(Func<LibrarySettings> library, Action<LibrarySettings> change, InstalledFonts installed)
    {
        this.library = library;
        this.change = change;
        this.installed = installed;
        AddCommand = new RelayCommand(Add, () => choiceToAdd is not null);
        RemoveCommand = new RelayCommand(() => Edit(s => FontListEditing.Remove(s, selectedFont!)), () => selectedFont is not null);
        MoveUpCommand = new RelayCommand(() => Edit(s => FontListEditing.Move(s, selectedFont!, up: true)), () => CanMove(up: true));
        MoveDownCommand = new RelayCommand(() => Edit(s => FontListEditing.Move(s, selectedFont!, up: false)), () => CanMove(up: false));
    }

    public IRelayCommand AddCommand { get; }
    public IRelayCommand RemoveCommand { get; }
    public IRelayCommand MoveUpCommand { get; }
    public IRelayCommand MoveDownCommand { get; }

    public IReadOnlyList<SettingsFontRow> Rows
    {
        get => rows;
        private set => SetProperty(ref rows, value);
    }

    /// <summary>The installed fonts not on the list, A–Z: only installed fonts can be added.</summary>
    public IReadOnlyList<string> Choices
    {
        get => choices;
        private set => SetProperty(ref choices, value);
    }

    public string? SelectedFont
    {
        get => selectedFont;
        set
        {
            if (SetProperty(ref selectedFont, value)) Commands();
        }
    }

    public string? ChoiceToAdd
    {
        get => choiceToAdd;
        set
        {
            if (SetProperty(ref choiceToAdd, value)) AddCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Rebuilds the rows and choices when the form's list changed, keeping the selection while its font is listed.</summary>
    internal void Refresh()
    {
        var fonts = library().StandardFonts;
        if (fonts == shown) return;
        shown = fonts;
        Rows = [.. fonts.Select(f => new SettingsFontRow(f, installed.Contains(f)))];
        var listed = fonts.ToHashSet(FontNames.Comparer);
        Choices = [.. installed.Names.Where(n => !listed.Contains(n))];
        if (choiceToAdd is not null && listed.Contains(choiceToAdd)) ChoiceToAdd = null;
        selectedFont = fonts.FirstOrDefault(f => FontNames.Comparer.Equals(f, selectedFont));
        OnPropertyChanged(nameof(SelectedFont)); // the list's rows are new objects, so it is told even when the name is the same
        Commands();
    }

    private void Add()
    {
        var result = FontListEditing.Add(library(), choiceToAdd!);
        if (!result.Succeeded) return; // the choices hold only fonts not listed
        selectedFont = choiceToAdd!.Trim();
        change(result.Settings);
    }

    /// <summary>Removing selects the font now in its place, or the last one.</summary>
    private void Edit(Func<LibrarySettings, LibrarySettings> edit)
    {
        var before = library();
        var after = edit(before);
        if (ReferenceEquals(after, before)) return;
        if (after.StandardFonts.Length < before.StandardFonts.Length)
        {
            var index = before.StandardFonts.IndexOf(selectedFont!, 0, FontNames.Comparer);
            selectedFont = after.StandardFonts.IsEmpty ? null : after.StandardFonts[Math.Min(index, after.StandardFonts.Length - 1)];
        }
        change(after);
    }

    private bool CanMove(bool up)
    {
        if (selectedFont is null) return false;
        var index = shown.IndexOf(selectedFont, 0, FontNames.Comparer);
        return up ? index > 0 : index >= 0 && index < shown.Length - 1;
    }

    private void Commands()
    {
        RemoveCommand.NotifyCanExecuteChanged();
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
}
