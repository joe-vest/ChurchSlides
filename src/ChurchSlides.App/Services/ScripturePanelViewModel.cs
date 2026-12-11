using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Services;

/// <summary>
/// What the Scripture panel needs from the app (C7.2b): the Library's Bibles to read while editing (SCR-008), and this
/// computer's settings, which remember the last chosen Bible (decision 14).
/// </summary>
public sealed record ScriptureEditing(Func<ScriptureSources> Sources, ILocalSettingsStore Local);

/// <summary>
/// The Service Editor's Scripture panel (C7.2 decisions 9, 14): shown in place of the Catalog search while a Scripture
/// Item is selected. Label, Bible, Reference, Template, Verse numbers and Reference line; each committed change is one
/// undo step of the Service. The label never regenerates; anything else does, asking first when the slides were edited
/// by hand (Cancel keeps the old value). An error keeps the reference as typed and the old slides, and shows beside the
/// reference. Use on the UI thread.
/// </summary>
public sealed class ScripturePanelViewModel : ObservableObject
{
    public const string RegenerateQuestion = "Regenerating replaces your edits to these slides. Continue?";
    public const string NoBibles = "Import a Bible in Settings ▸ Bibles.";
    public const string NoReferenceBoxText = "This Template has no 'reference' box.";
    public const string CategoryDefault = "Scripture Category default";

    private readonly ServiceEditorViewModel editor;
    private readonly LoadedLibrary library;
    private readonly IServicePrompts prompts;
    private readonly ScriptureEditing? editing;
    private ScriptureItem? item;

    /// <summary>The item the last edit returned, with its error and reference-box flag; they show while it is unchanged.</summary>
    private (ScriptureItem? Item, string? Error, bool NoReferenceBox) result;

    internal ScripturePanelViewModel(ServiceEditorViewModel editor, LoadedLibrary library, IServicePrompts prompts, ScriptureEditing? editing)
    {
        this.editor = editor;
        this.library = library;
        this.prompts = prompts;
        this.editing = editing;
    }

    /// <summary>"Old Testament reading": the slot's name, shown while the reference is empty (SCR-021).</summary>
    public string Label
    {
        get => item?.Scripture.Label ?? "";
        set
        {
            if (item is not null && (value ?? "").Trim() != item.Scripture.Label)
                Commit(new ScriptureEdit(ScriptureItems.SetLabel(item, value ?? "")));
        }
    }

    /// <summary>The Library's Bibles by name (SCR-004).</summary>
    public IReadOnlyList<EditorChoice<string>> BibleChoices => [.. library.Bibles.Select(b => new EditorChoice<string>(b.Id.ToString(), b.Name))];

    /// <summary>The item's Bible; null when it is no longer in the Library (the notice says so).</summary>
    public EditorChoice<string>? Bible
    {
        get => BibleChoices.FirstOrDefault(c => c.Value == item?.Scripture.BibleId);
        set
        {
            if (item is null || value is null || value.Value == item.Scripture.BibleId) return;
            if (Regenerate((s, sources) => ScriptureItems.SetBible(s, value.Value, sources)))
                editing?.Local.Save(editing.Local.Load() with { LastBibleId = value.Value });
        }
    }

    /// <summary>The reference as typed, such as <c>Rom 8:28-39; Ps 23</c>; empty makes the item a Placeholder again.</summary>
    public string Reference
    {
        get => item?.Scripture.Reference ?? "";
        set
        {
            if (item is not null && (value ?? "").Trim() != item.Scripture.Reference)
                Regenerate((s, sources) => ScriptureItems.SetReference(s, value ?? "", sources));
        }
    }

    /// <summary>"Scripture Category default", then the Library's Templates by name (TPL-010); a deleted one is kept last (TPL-014).</summary>
    public IReadOnlyList<EditorChoice<Id<Template>?>> TemplateChoices =>
        TemplateChoiceList.Build(CategoryDefault, library.Templates, item?.Scripture.TemplateId, CategoryDefault);

    public EditorChoice<Id<Template>?>? Template
    {
        get => TemplateChoices.FirstOrDefault(c => c.Value == item?.Scripture.TemplateId);
        set
        {
            if (item is not null && value is not null && value.Value != item.Scripture.TemplateId)
                Regenerate((s, sources) => ScriptureItems.SetTemplate(s, value.Value, sources));
        }
    }

    /// <summary>SCR-009.</summary>
    public bool ShowVerseNumbers
    {
        get => item?.Scripture.ShowVerseNumbers ?? true;
        set
        {
            if (item is not null && value != item.Scripture.ShowVerseNumbers)
                Regenerate((s, sources) => ScriptureItems.SetVerseNumbers(s, value, sources));
        }
    }

    /// <summary>SCR-010: in the Template's box named <c>reference</c>.</summary>
    public bool ShowReferenceLine
    {
        get => item?.Scripture.ShowReferenceLine ?? true;
        set
        {
            if (item is not null && value != item.Scripture.ShowReferenceLine)
                Regenerate((s, sources) => ScriptureItems.SetReferenceLine(s, value, sources));
        }
    }

    /// <summary>Why the last change made no slides ("No book called 'Jhon'."), beside the reference; null when it worked.</summary>
    public string? Error => ReferenceEquals(result.Item, item) ? result.Error : null;

    /// <summary>No Bibles to choose, a Bible no longer in the Library, or a Template with no reference box.</summary>
    public string? Notice =>
        item is null ? null
        : library.Bibles.Count == 0 ? NoBibles
        : item.Scripture.BibleId.Length > 0 && Bible is null ? ScriptureItems.BibleMissing
        : ReferenceEquals(result.Item, item) && result.NoReferenceBox ? NoReferenceBoxText
        : null;

    /// <summary>Not while the slides are open in the Show Editor (C2.5 decision 13).</summary>
    public bool CanEdit => item is not null && !editor.IsOpenInCopyEditor(item.Id);

    public string? CanEditToolTip => CanEdit ? null : ServiceEditorViewModel.CopyOpenReason;

    /// <summary>Regenerate: makes the slides again from the settings, asking first when they were edited (SCR-012).</summary>
    public void Regenerate() => Regenerate(ScriptureItems.Regenerate);

    /// <summary>The selected item changed (or the Service did): shows it, or nothing.</summary>
    internal void Show(ScriptureItem? selected)
    {
        item = selected;
        foreach (var name in new[]
                 {
                     nameof(Label), nameof(BibleChoices), nameof(Bible), nameof(Reference), nameof(TemplateChoices), nameof(Template),
                     nameof(ShowVerseNumbers), nameof(ShowReferenceLine), nameof(Error), nameof(Notice), nameof(CanEdit), nameof(CanEditToolTip),
                 })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>True when the change was made; false when the operator kept the hand edits, which shows the old value again.</summary>
    private bool Regenerate(Func<ScriptureItem, ScriptureSources, ScriptureEdit> change)
    {
        if (item is null || editing is null || !CanEdit) return false;
        if (item.SlidesEdited && !prompts.Confirm(RegenerateQuestion, "Regenerate"))
        {
            Show(item);
            return false;
        }
        Commit(change(item, editing.Sources()));
        return true;
    }

    private void Commit(ScriptureEdit edit)
    {
        result = (edit.Item, edit.Error, edit.NoReferenceBox);
        editor.ReplaceScripture(edit.Item); // the editor refreshes, which shows the item here again
        Show(edit.Item);
    }
}
