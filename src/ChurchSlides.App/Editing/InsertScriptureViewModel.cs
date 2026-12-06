using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.App.Services;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;

namespace ChurchSlides.App.Editing;

/// <summary>
/// The Insert Scripture dialog (SCR-022; C7.3 decisions 7, 8): Bible, Reference, Verse numbers and Reference line.
/// <see cref="Insert"/> makes the slides for <c>host</c>; an error keeps the dialog open with the reference as typed.
/// The checkboxes start on each time (rule 7); the Bible is the last chosen on this computer, else the first by name.
/// </summary>
public sealed class InsertScriptureViewModel : ObservableObject
{
    private readonly Show host;
    private readonly LoadedLibrary library;
    private readonly ScriptureEditing editing;
    private EditorChoice<string>? bible;
    private string reference = "";
    private bool showVerseNumbers = true;
    private bool showReferenceLine = true;
    private string? error;

    public InsertScriptureViewModel(Show host, LoadedLibrary library, ScriptureEditing editing)
    {
        this.host = host;
        this.library = library;
        this.editing = editing;
        BibleChoices = [.. library.Bibles.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).Select(b => new EditorChoice<string>(b.Id.ToString(), b.Name))];
        var first = ScriptureItems.DefaultBible(editing.Local.Load().LastBibleId, library.Bibles);
        bible = BibleChoices.FirstOrDefault(c => c.Value == first);
    }

    /// <summary>The Library's Bibles by name (SCR-004).</summary>
    public IReadOnlyList<EditorChoice<string>> BibleChoices { get; }

    public EditorChoice<string>? Bible
    {
        get => bible;
        set
        {
            if (SetProperty(ref bible, value)) Changed();
        }
    }

    /// <summary>As typed, such as <c>Rom 8:28-39; Ps 23</c>.</summary>
    public string Reference
    {
        get => reference;
        set
        {
            if (SetProperty(ref reference, value ?? "")) Changed();
        }
    }

    /// <summary>SCR-009.</summary>
    public bool ShowVerseNumbers
    {
        get => showVerseNumbers;
        set => SetProperty(ref showVerseNumbers, value);
    }

    /// <summary>SCR-010: in the Template's box named <c>reference</c>.</summary>
    public bool ShowReferenceLine
    {
        get => showReferenceLine;
        set
        {
            if (SetProperty(ref showReferenceLine, value)) OnPropertyChanged(nameof(ReferenceBoxNote));
        }
    }

    /// <summary>"Import a Bible in Settings ▸ Bibles." while the Library has none.</summary>
    public string? NoBiblesText => BibleChoices.Count == 0 ? ScripturePanelViewModel.NoBibles : null;

    /// <summary>The reference line is on but the slides' Template has no <c>reference</c> box (Insert still works).</summary>
    public string? ReferenceBoxNote =>
        ShowReferenceLine && !ScriptureGenerator.HasReferenceBox(ScriptureInsertion.TemplateFor(host, library.TemplateSet))
            ? ScripturePanelViewModel.NoReferenceBoxText
            : null;

    public bool CanInsert => Bible is not null && Reference.Trim().Length > 0;

    /// <summary>Why the last Insert made nothing ("No book called 'Jhon'."), under the reference.</summary>
    public string? Error
    {
        get => error;
        private set => SetProperty(ref error, value);
    }

    /// <summary>What <see cref="Insert"/> made; empty until it worked.</summary>
    public ImmutableArray<Slide> Slides { get; private set; } = [];

    /// <summary>
    /// Makes the slides. True when it worked: the chosen Bible becomes this computer's last chosen. False shows the error.
    /// </summary>
    public bool Insert()
    {
        if (!CanInsert) return false;
        var spec = new ScriptureSpec
        {
            BibleId = Bible!.Value,
            Reference = Reference.Trim(),
            ShowVerseNumbers = ShowVerseNumbers,
            ShowReferenceLine = ShowReferenceLine,
        };
        var made = ScriptureInsertion.Make(host, spec, editing.Sources());
        Error = made.Error;
        if (made.Error is not null) return false;

        Slides = made.Slides;
        editing.Local.Save(editing.Local.Load() with { LastBibleId = spec.BibleId });
        return true;
    }

    private void Changed()
    {
        Error = null;
        OnPropertyChanged(nameof(CanInsert));
    }
}
