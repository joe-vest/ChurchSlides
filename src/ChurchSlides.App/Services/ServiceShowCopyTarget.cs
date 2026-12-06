using System.Globalization;
using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Services;

/// <summary>
/// A Service item's Show opened in the Show editor from the Service editor (C2.5 decisions 10-13, SVC-022): every change
/// goes straight into the Service editor's draft, so there is no separate draft, and Save saves the whole Service. A
/// reference forks into a Show Copy on the first change (<see cref="ShowCopying.Fork"/>, which keeps the item, slide and
/// Text Box Ids, so a presenting session stays on its slide, LIVE-040); opening and closing with no change leaves the
/// reference. A Scripture Item's generated slides are edited in place and marked edited (SCR-011). Closing never
/// prompts: the Service editor does.
/// </summary>
public sealed class ServiceShowCopyTarget : IShowEditTarget
{
    private readonly ServiceEditorViewModel editor;

    /// <summary>The Show as it was when opened: the catalog Show of a reference, to fork from.</summary>
    private readonly Show opened;

    private bool dropChanges;
    private bool closed;

    internal ServiceShowCopyTarget(ServiceEditorViewModel editor, Id<ServiceItem> itemId, Show opened)
    {
        this.editor = editor;
        this.opened = opened;
        ItemId = itemId;
    }

    /// <summary>The Service editor ended this copy editor (closing, reloading): its window must close.</summary>
    public event Action? Ended;

    public Id<ServiceItem> ItemId { get; }

    public Show Show => Item switch
    {
        ShowCopyItem copy => copy.LocalShow,
        ScriptureItem { Generated: { } generated } => generated,
        _ => opened,
    };

    public bool IsDirty => editor.IsDirty;

    public string Title =>
        string.Create(CultureInfo.CurrentCulture, $"{Show.Title} ({editor.Service.Name}, {editor.Service.Date:d MMM})") + (IsDirty ? " ●" : "");

    public string SaveToolTip => "Saves the whole Service, with any other unsaved changes to it (Ctrl+S)";

    /// <summary>The item's skips are set in the Service editor (SVC-027).</summary>
    public bool HasSkipMarks => false;

    private ServiceItem? Item => editor.Service.Items.FirstOrDefault(i => i.Id == ItemId);

    public void Change(Show show)
    {
        if (closed || dropChanges) return;
        if (Item is ScriptureItem { Generated: { } generated } scripture)
        {
            // The generated slides edited by hand: regenerating asks first from now on (C7.2 decision 12, SCR-012).
            editor.ApplyFromCopy(scripture with { Generated = show with { Id = generated.Id }, SlidesEdited = true });
            return;
        }
        var copy = Item switch
        {
            ShowCopyItem c => c,
            ShowReferenceItem r when r.ShowId == opened.Id => ShowCopying.Fork(r, opened),
            _ => null,
        };
        if (copy is not null) editor.ApplyFromCopy(copy with { LocalShow = show with { Id = copy.LocalShow.Id } });
    }

    /// <summary>The Service editor offered the Service's draft when it opened.</summary>
    public string? OfferDraft(IEditorPrompts prompts) => null;

    /// <summary>Saves the whole Service, asking over the copy editor's window (SAFE-001).</summary>
    public SaveEnd Save(IEditorPrompts prompts) => editor.SaveService(prompts);

    /// <summary>Never prompts: the changes are already in the Service editor, which prompts on close (decision 12).</summary>
    public bool ConfirmClose(IEditorPrompts prompts, Func<bool> save) => true;

    public void AutosaveIfDue() => editor.Tick();

    public void AutosaveNow() => editor.Deactivated();

    /// <summary>The Service editor shows its own notices.</summary>
    public string? NoticeFor(LibraryChanges changes) => null;

    /// <summary>The copy editor's window closed.</summary>
    public void Close()
    {
        if (closed) return;
        closed = true;
        editor.CopyClosed(this);
    }

    /// <summary>
    /// Asks the window to close. With <paramref name="keepPending"/> (the Service editor is closing) a typing pause the
    /// window flushes while closing still reaches the draft; without it (a reload) it is dropped.
    /// </summary>
    internal void End(bool keepPending)
    {
        if (closed) return;
        dropChanges = !keepPending;
        Ended?.Invoke(); // the window closes, flushing any typing pause, and calls Close
        Close();
    }
}
