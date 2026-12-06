using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.Engine;

/// <summary>
/// What <see cref="LoadedLibrary.Apply"/> reloaded, or what one of our own saves changed (<see cref="IsOwn"/>, C2.4
/// decision 16). Removed objects are listed too.
/// </summary>
public sealed record LibraryChanges(
    IReadOnlySet<Id<Service>> Services,
    IReadOnlySet<Id<Show>> Shows,
    bool Templates,
    bool Categories,
    bool Settings,
    bool IsOwn = false,
    bool ServiceTemplates = false,
    bool Bibles = false)
{
    /// <summary>Our own change to some Shows and, when <paramref name="categories"/>, to the Category list.</summary>
    public static LibraryChanges Own(IEnumerable<Id<Show>> shows, bool categories = false) =>
        new(new HashSet<Id<Service>>(), shows.ToHashSet(), false, categories, false, IsOwn: true);

    /// <summary>Our own change to one Service (C2.5a).</summary>
    public static LibraryChanges Own(Id<Service> service) =>
        new(new HashSet<Id<Service>> { service }, new HashSet<Id<Show>>(), false, false, false, IsOwn: true);

    /// <summary>Our own change to a Template (C3.1a).</summary>
    public static LibraryChanges OwnTemplates() =>
        new(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), true, false, false, IsOwn: true);

    /// <summary>Our own change to the Service Templates (C3.3a).</summary>
    public static LibraryChanges OwnServiceTemplates() =>
        new(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), false, false, false, IsOwn: true, ServiceTemplates: true);

    /// <summary>Our own change to a Bible's record (C7.1b).</summary>
    public static LibraryChanges OwnBibles() =>
        new(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), false, false, false, IsOwn: true, Bibles: true);

    /// <summary>Our own change to library.json (C2.6a).</summary>
    public static LibraryChanges OwnSettings() =>
        new(new HashSet<Id<Service>>(), new HashSet<Id<Show>>(), false, false, true, IsOwn: true);

    public bool IsEmpty => Services.Count == 0 && Shows.Count == 0 && !Templates && !Categories && !Settings && !ServiceTemplates && !Bibles;
}

/// <summary>
/// The Library in memory, which the app presents from (ARCH 5.1). Files that can't be read are left out (the monitor
/// lists them, LIB-009). Not thread-safe: load and apply on the UI thread.
/// </summary>
public sealed class LoadedLibrary
{
    private readonly Dictionary<Id<Show>, Show> _shows = [];
    private readonly Dictionary<Id<Service>, Service> _services = [];
    private readonly Dictionary<Id<Template>, Template> _templates = [];
    private readonly Dictionary<Id<ServiceTemplate>, ServiceTemplate> _serviceTemplates = [];
    private readonly Dictionary<Id<Bible>, Bible> _bibles = [];
    private CategoryList _categories = new();

    private LoadedLibrary()
    {
    }

    /// <summary>Every Service, newest date first (C2.2 decision 5).</summary>
    public IReadOnlyList<Service> Services { get; private set; } = [];

    public TemplateSet TemplateSet { get; private set; } = TemplateSet.Empty;

    public LibrarySettings Settings { get; private set; } = new();

    public static LoadedLibrary Load(ILibrary library)
    {
        var loaded = new LoadedLibrary();
        foreach (var show in Values(library.Shows.LoadAll())) loaded._shows[show.Id] = show;
        foreach (var service in Values(library.Services.LoadAll())) loaded._services[service.Id] = service;
        foreach (var template in Values(library.Templates.LoadAll())) loaded._templates[template.Id] = template;
        foreach (var template in Values(library.ServiceTemplates.LoadAll())) loaded._serviceTemplates[template.Id] = template;
        foreach (var bible in Values(library.Bibles.LoadAll())) loaded._bibles[bible.Id] = bible;
        loaded._categories = library.Categories.Load().Result.Value ?? new();
        loaded.Settings = library.Settings.Load().Result.Value ?? new();
        loaded.Rebuild();
        return loaded;
    }

    /// <summary>Every Show, by title.</summary>
    public IReadOnlyList<Show> Shows => [.. _shows.Values.OrderBy(s => s.Title, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>Every Category, by name (CAT-002). Scripture is always there (CAT-010).</summary>
    public IReadOnlyList<Category> Categories { get; private set; } = [];

    /// <summary>
    /// Takes a Show the app itself just saved. The watcher doesn't report our own saves, so editors call this
    /// (C2.3 decision 15).
    /// </summary>
    public void Put(Show show) => _shows[show.Id] = show;

    /// <summary>Drops a Show the app itself just deleted (C2.4 decision 16).</summary>
    public void Remove(Id<Show> id) => _shows.Remove(id);

    /// <summary>Takes a Service the app itself just saved; the list stays newest first (C2.5a).</summary>
    public void Put(Service service)
    {
        _services[service.Id] = service;
        Rebuild();
    }

    /// <summary>Drops a Service the app itself just deleted (C2.5a).</summary>
    public void Remove(Id<Service> id)
    {
        if (_services.Remove(id)) Rebuild();
    }

    /// <summary>Every Template, by name.</summary>
    public IReadOnlyList<Template> Templates => [.. _templates.Values.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>Takes a Template the app itself just saved (C3.1a).</summary>
    public void Put(Template template)
    {
        _templates[template.Id] = template;
        Rebuild();
    }

    /// <summary>Drops a Template the app itself just deleted (C3.1a).</summary>
    public void Remove(Id<Template> id)
    {
        if (_templates.Remove(id)) Rebuild();
    }

    /// <summary>Every Service Template, by name (SVC-030).</summary>
    public IReadOnlyList<ServiceTemplate> ServiceTemplates => [.. _serviceTemplates.Values.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)];

    public ServiceTemplate? FindServiceTemplate(Id<ServiceTemplate> id) => _serviceTemplates.GetValueOrDefault(id);

    /// <summary>Takes a Service Template the app itself just saved (C3.3a).</summary>
    public void Put(ServiceTemplate template) => _serviceTemplates[template.Id] = template;

    /// <summary>Drops a Service Template the app itself just deleted (C3.3a).</summary>
    public void Remove(Id<ServiceTemplate> id) => _serviceTemplates.Remove(id);

    /// <summary>Every imported Bible, by name (SCR-004).</summary>
    public IReadOnlyList<Bible> Bibles => [.. _bibles.Values.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase)];

    public Bible? FindBible(Id<Bible> id) => _bibles.GetValueOrDefault(id);

    /// <summary>Takes a Bible the app itself just imported or saved (C7.1b).</summary>
    public void Put(Bible bible) => _bibles[bible.Id] = bible;

    /// <summary>Takes a Category list the app itself just saved (C2.4 decision 16).</summary>
    public void PutCategories(CategoryList list)
    {
        _categories = list;
        Rebuild();
    }

    /// <summary>Takes Library settings the app itself just saved; the Library default Template changes with them (C2.6a).</summary>
    public void PutSettings(LibrarySettings settings)
    {
        Settings = settings;
        Rebuild();
    }

    /// <summary>Backs the session's <c>findShow</c>. Null means missing (SVC-026).</summary>
    public Show? FindShow(Id<Show> id) => _shows.GetValueOrDefault(id);

    public Service? FindService(Id<Service> id) => _services.GetValueOrDefault(id);

    /// <summary>
    /// Reloads the files a watcher update names (LIB-007). An unavailable Library changes nothing: what is in memory
    /// keeps presenting.
    /// </summary>
    public LibraryChanges Apply(LibraryUpdate update, ILibrary library)
    {
        var services = new HashSet<Id<Service>>();
        var shows = new HashSet<Id<Show>>();
        bool templates = false, categories = false, settings = false, serviceTemplates = false, bibles = false;

        foreach (var change in update.Changes)
        {
            switch (change.Kind)
            {
                case LibraryFileKind.Show when change.Id is { } id:
                    Reload(_shows, new Id<Show>(id), library.Shows);
                    shows.Add(new(id));
                    break;
                case LibraryFileKind.Service when change.Id is { } id:
                    Reload(_services, new Id<Service>(id), library.Services);
                    services.Add(new(id));
                    break;
                case LibraryFileKind.Template when change.Id is { } id:
                    Reload(_templates, new Id<Template>(id), library.Templates);
                    templates = true;
                    break;
                case LibraryFileKind.ServiceTemplate when change.Id is { } id:
                    Reload(_serviceTemplates, new Id<ServiceTemplate>(id), library.ServiceTemplates);
                    serviceTemplates = true;
                    break;
                case LibraryFileKind.Bible when change.Id is { } id:
                    Reload(_bibles, new Id<Bible>(id), library.Bibles);
                    bibles = true;
                    break;
                case LibraryFileKind.Categories:
                    _categories = library.Categories.Load().Result.Value ?? _categories;
                    categories = true;
                    break;
                case LibraryFileKind.Settings:
                    Settings = library.Settings.Load().Result.Value ?? Settings;
                    settings = true;
                    break;
            }
        }

        Rebuild();
        return new(services, shows, templates, categories, settings, ServiceTemplates: serviceTemplates, Bibles: bibles);
    }

    private static void Reload<T>(Dictionary<Id<T>, T> map, Id<T> id, IObjectRepository<T> repository) where T : class
    {
        if (repository.Load(id) is { NameMatchesId: true, Result.Value: { } value }) map[id] = value;
        else map.Remove(id);
    }

    private static IEnumerable<T> Values<T>(IReadOnlyList<LoadedFile<T>> files) where T : class =>
        files.Where(f => f.NameMatchesId).Select(f => f.Result.Value).OfType<T>();

    private void Rebuild()
    {
        Services = [.. _services.Values.OrderByDescending(s => s.Date).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)];
        Categories = [.. _categories.Categories.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)];
        TemplateSet = new TemplateSet(_templates.Values, _categories.Categories, Settings.DefaultTemplateId);
    }
}
