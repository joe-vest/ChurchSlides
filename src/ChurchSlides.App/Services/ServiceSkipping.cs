using ChurchSlides.App.Editing;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Services;

/// <summary>
/// Skip or Include a slide of a Service that no editor has open (LIVE-043, C3.4 decision 3): a short-lived edit session
/// changes the item, saves through the overwrite check and goes away. No WPF; the questions come through
/// <see cref="IEditorPrompts"/>.
/// </summary>
public sealed class ServiceSkipping(Func<Id<Service>, (ServiceEditSession? Session, string? Problem)> open, LoadedLibrary library, IDraftStore drafts)
{
    /// <summary>True when the change is saved. A refusal (cued audio, SVC-025) or a failed save is reported through <paramref name="prompts"/>.</summary>
    public bool SetSkipped(Id<Service> serviceId, Id<ServiceItem> itemId, Id<Slide> slideId, bool skipped, IEditorPrompts prompts)
    {
        var (session, problem) = open(serviceId);
        if (session is null)
        {
            prompts.ShowError(problem ?? "The Service can't be opened.");
            return false;
        }

        var item = session.Draft.Items.OfType<ShowItem>().FirstOrDefault(i => i.Id == itemId);
        var show = item is null ? null : ServiceSequence.Build(session.Draft, library.FindShow).Items.First(i => i.ItemId == itemId).Show;
        if (item is null || show is null) return false;

        var result = SkipRules.SetSkipped(item, show, slideId, skipped);
        if (!result.Succeeded)
        {
            prompts.ShowError(result.RefusedReason!);
            return false;
        }

        // A crash draft isn't ours to discard: Save removes it, so it is put back after (it then reads as changed elsewhere).
        var draft = drafts.Load(DraftKind.Service, serviceId.Value);
        session.Change(ServiceItems.Replace(session.Draft, result.Value));
        var end = EditorFlows.Save(session, prompts, session.Draft.Name);
        if (draft is not null && end is SaveEnd.Saved)
            drafts.Save(DraftKind.Service, serviceId.Value, draft.Text, draft.BaseStamp);
        return end is SaveEnd.Saved or SaveEnd.SavedAsCopy;
    }
}
