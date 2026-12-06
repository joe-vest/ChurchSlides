namespace ChurchSlides.Storage;

/// <summary>Where each kind of file lives inside a Library folder (LIB-002, FRD section 5).</summary>
public sealed class LibraryLayout
{
    public LibraryLayout(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    public string SettingsFile => Path.Combine(Root, "library.json");
    public string CategoriesFile => Path.Combine(Root, "categories.json");
    public string ShowsFolder => Path.Combine(Root, "shows");
    public string ServicesFolder => Path.Combine(Root, "services");
    public string TemplatesFolder => Path.Combine(Root, "templates");
    public string ServiceTemplatesFolder => Path.Combine(Root, "service-templates");
    public string ServiceStateFolder => Path.Combine(Root, "service-state");
    public string MediaFolder => Path.Combine(Root, "media");

    /// <summary>Each Bible as <c>{id}.json</c> (name and abbreviation) beside its original <c>{id}.xml</c> (C7.1 decision 1).</summary>
    public string BiblesFolder => Path.Combine(Root, "bibles");

    /// <summary>The CCLI usage logs, one per Service (CCLI-013). Not Library objects: the watcher ignores <c>logs/</c>.</summary>
    public string UsageLogFolder => Path.Combine(Root, "logs", "ccli");
}
