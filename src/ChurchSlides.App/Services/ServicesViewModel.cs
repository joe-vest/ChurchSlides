using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Services;

/// <summary>A Service in the Services window: "Sun 6 Dec 2026  Sunday Service".</summary>
public sealed record ServiceListRow(Id<Service> Id, string Label);

/// <summary>A Service Template in the Service Templates tab (C3.3 decision 7).</summary>
public sealed record ServiceTemplateRow(Id<ServiceTemplate> Id, string Name);

/// <summary>
/// The Services window (C2.5 decisions 3-5; SVC-003, SVC-004): the Services newest first and New, Duplicate, Edit and
/// Delete through <see cref="ServiceOperations"/>, and the Service Templates tab (C3.3 decisions 6 and 7). Name and date are changed in the editor, so there is no Rename. The
/// list follows every Library change through <see cref="OnLibraryChanged"/>. Use on the UI thread.
/// </summary>
public sealed class ServicesViewModel : ObservableObject
{
    private readonly LoadedLibrary loaded;
    private readonly ServiceOperations operations;
    private readonly ServiceTemplateOperations templates;
    private readonly IServicePrompts prompts;
    private readonly IClock clock;
    private readonly Func<Id<Service>, bool> isPresenting;
    private readonly Func<Id<Service>, bool> isOpenInEditor;
    private readonly Action<Id<Service>> openEditor;
    private readonly IRelayCommand[] needSelection;
    private IReadOnlyList<ServiceListRow> services = [];
    private ServiceListRow? selected;
    private IReadOnlyList<ServiceTemplateRow> serviceTemplates = [];
    private ServiceTemplateRow? selectedTemplate;

    /// <param name="openEditor">Opens the Service in its editor, or brings that editor forward.</param>
    public ServicesViewModel(
        LoadedLibrary loaded,
        ServiceOperations operations,
        ServiceTemplateOperations templates,
        IServicePrompts prompts,
        IClock clock,
        Func<Id<Service>, bool> isPresenting,
        Func<Id<Service>, bool> isOpenInEditor,
        Action<Id<Service>> openEditor)
    {
        this.loaded = loaded;
        this.operations = operations;
        this.templates = templates;
        this.prompts = prompts;
        this.clock = clock;
        this.isPresenting = isPresenting;
        this.isOpenInEditor = isOpenInEditor;
        this.openEditor = openEditor;

        NewCommand = new RelayCommand(New);
        DuplicateCommand = new RelayCommand(() => WithSelected(Duplicate), HasSelection);
        EditCommand = new RelayCommand(() => WithSelected(s => openEditor(s.Id)), HasSelection);
        DeleteCommand = new RelayCommand(() => WithSelected(Delete), HasSelection);
        needSelection = [DuplicateCommand, EditCommand, DeleteCommand];
        RenameTemplateCommand = new RelayCommand(RenameTemplate, () => SelectedTemplate is not null);
        DeleteTemplateCommand = new RelayCommand(DeleteTemplate, () => SelectedTemplate is not null);
        Refresh();
    }

    public IRelayCommand NewCommand { get; }
    public IRelayCommand DuplicateCommand { get; }

    /// <summary>Also double-click and Enter (decision 3).</summary>
    public IRelayCommand EditCommand { get; }
    public IRelayCommand DeleteCommand { get; }

    /// <summary>Rename… in the Service Templates tab (decision 7).</summary>
    public IRelayCommand RenameTemplateCommand { get; }

    /// <summary>Delete in the Service Templates tab, confirmed; Services made from it are kept (decision 7).</summary>
    public IRelayCommand DeleteTemplateCommand { get; }

    /// <summary>The Service Templates by name (decision 7).</summary>
    public IReadOnlyList<ServiceTemplateRow> ServiceTemplates
    {
        get => serviceTemplates;
        private set => SetProperty(ref serviceTemplates, value);
    }

    public ServiceTemplateRow? SelectedTemplate
    {
        get => selectedTemplate;
        set
        {
            if (!SetProperty(ref selectedTemplate, value)) return;
            RenameTemplateCommand.NotifyCanExecuteChanged();
            DeleteTemplateCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Newest date first (SVC-004).</summary>
    public IReadOnlyList<ServiceListRow> Services
    {
        get => services;
        private set => SetProperty(ref services, value);
    }

    public ServiceListRow? Selected
    {
        get => selected;
        set
        {
            if (!SetProperty(ref selected, value)) return;
            foreach (var command in needSelection) command.NotifyCanExecuteChanged();
        }
    }

    /// <summary>After a Library change, ours included: the list again, keeping the selection where it still exists.</summary>
    public void OnLibraryChanged() => Refresh();

    private DateOnly Today => DateOnly.FromDateTime(clock.Now.DateTime);

    private bool HasSelection() => Selected is not null;

    private void WithSelected(Action<Service> action)
    {
        if (Selected is { } row && loaded.FindService(row.Id) is { } service) action(service);
    }

    /// <summary>
    /// SVC-003, C3.3 decision 6: Start from Blank or a Service Template, a name and the coming Sunday. The start is preset to
    /// the template the newest Service was made from, else Blank; the name to that template's name. The Service is saved
    /// at once, then opened.
    /// </summary>
    private void New()
    {
        var all = loaded.ServiceTemplates;
        var newest = loaded.Services.FirstOrDefault();
        var preset = all.FirstOrDefault(t => t.Id == newest?.CreatedFromServiceTemplateId);
        if (prompts.AskNewService(all, preset?.Id, preset?.Name ?? "", ServiceDates.ComingSunday(Today)) is not { } answer) return;

        var result = answer.TemplateId is { } templateId
            ? operations.CreateFromTemplate(templateId, answer.Name, answer.Date)
            : operations.Create(answer.Name, answer.Date);
        if (Report(result) is { ServiceId: { } id })
        {
            Select(id);
            openEditor(id);
        }
    }

    /// <summary>Decision 4: preset to the original's name and the Sunday after the later of its date and today; the copy is selected.</summary>
    private void Duplicate(Service service)
    {
        if (prompts.AskNameAndDate("Duplicate Service", service.Name, ServiceDates.SundayAfter(service.Date, Today)) is not { } answer) return;
        if (Report(operations.Duplicate(service.Id, answer.Name, answer.Date)) is { ServiceId: { } id }) Select(id);
    }

    /// <summary>Decision 5: refused while presenting or open in an editor (which comes forward), else confirmed.</summary>
    private void Delete(Service service)
    {
        if (isPresenting(service.Id))
        {
            prompts.ShowError(ServiceOperations.PresentingReason);
            return;
        }
        if (isOpenInEditor(service.Id))
        {
            prompts.ShowError(ServiceOperations.OpenInEditorReason);
            openEditor(service.Id);
            return;
        }
        if (prompts.Confirm($"Delete \"{service.Name}\" ({Date(service)})?\n\nThis can't be undone in ChurchSlides.", "Delete"))
            Report(operations.Delete(service.Id));
    }

    private void RenameTemplate()
    {
        if (SelectedTemplate is not { } row) return;
        if (prompts.AskText("Rename", $"Rename the Service Template \"{row.Name}\":", row.Name) is not { } name) return;
        ReportTemplate(templates.Rename(row.Id, name));
    }

    private void DeleteTemplate()
    {
        if (SelectedTemplate is not { } row) return;
        if (prompts.Confirm($"Delete the Service Template \"{row.Name}\"?\n\nServices made from it are kept.", "Delete"))
            ReportTemplate(templates.Delete(row.Id));
    }

    private void ReportTemplate(ServiceTemplateResult result)
    {
        switch (result)
        {
            case ServiceTemplateResult.NameInUse:
                prompts.ShowError("Another Service Template has that name.");
                break;
            case ServiceTemplateResult.ChangedElsewhere:
                prompts.ShowError("The Service Template was changed or deleted elsewhere. The list shows the latest; try again.");
                break;
            case ServiceTemplateResult.Refused refused:
                prompts.ShowError(refused.Reason);
                break;
            case ServiceTemplateResult.Failed failed:
                prompts.ShowError(failed.Message);
                break;
        }
    }

    private void Select(Id<Service> id) => Selected = Services.FirstOrDefault(s => s.Id == id) ?? Selected;

    private void Refresh()
    {
        var keep = Selected?.Id;
        Services = [.. loaded.Services.Select(s => new ServiceListRow(s.Id, $"{Date(s)}  {s.Name}"))];
        Selected = Services.FirstOrDefault(s => s.Id == keep) ?? Services.FirstOrDefault();

        var keepTemplate = SelectedTemplate?.Id;
        ServiceTemplates = [.. loaded.ServiceTemplates.Select(t => new ServiceTemplateRow(t.Id, t.Name))];
        SelectedTemplate = ServiceTemplates.FirstOrDefault(t => t.Id == keepTemplate) ?? ServiceTemplates.FirstOrDefault();
    }

    private static string Date(Service service) => service.Date.ToString("ddd d MMM yyyy", CultureInfo.CurrentCulture);

    /// <summary>Tells the operator what went wrong. The Done result when it worked.</summary>
    private ServiceResult.Done? Report(ServiceResult result)
    {
        switch (result)
        {
            case ServiceResult.Done done:
                return done;
            case ServiceResult.ChangedElsewhere:
                prompts.ShowError("The Service was changed or deleted elsewhere. The list shows the latest; try again.");
                break;
            case ServiceResult.Refused refused:
                prompts.ShowError(refused.Reason);
                break;
            case ServiceResult.Failed failed:
                prompts.ShowError(failed.Message);
                break;
        }
        return null;
    }
}
