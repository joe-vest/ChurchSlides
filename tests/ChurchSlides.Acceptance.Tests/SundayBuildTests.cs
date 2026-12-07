using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Text;
using ChurchSlides.Engine;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.Acceptance.Tests;

/// <summary>
/// AS-01 up to the Service build step (no Scripture Item yet): a Service is started from the sample "Sunday Morning"
/// Service Template, each Placeholder is filled through the search with its own Category and Kind filters, the Variables
/// are set and the Service is saved (SVC-003, SVC-031, SVC-032, VAR-004, CAT-006).
/// </summary>
public sealed class SundayBuildTests : IDisposable
{
    private static readonly DateOnly NextSunday = new(2026, 12, 13);

    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesAcceptance", Guid.NewGuid().ToString("N"));

    private string LibraryFolder => Path.Combine(root, "Library");

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    [Fact]
    public void AS_01_sunday_build_from_the_sunday_morning_template()
    {
        var library = new FolderLibrary(LibraryFolder);
        Assert.Empty(SampleLibrary.Write(library));
        var loaded = LoadedLibrary.Load(library);
        var search = new CatalogSearch();
        search.Load(library);
        var drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "local")));
        var services = new ServiceOperations(library, loaded, drafts, _ => false, _ => false, _ => { });

        // New from "Sunday Morning": every Placeholder is unfilled, every Variable "not filled" (VAR-004).
        var created = Assert.IsType<ServiceResult.Done>(services.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Sunday 13 Dec", NextSunday));
        var file = library.Services.Load(created.ServiceId!.Value)!;
        var service = file.Result.Value!;
        Assert.Equal(SampleLibrary.ServiceTemplateId, service.CreatedFromServiceTemplateId);
        Assert.Equal(
            ["Opening song", "Hymn", "Communion liturgy", "Response song", "Sermon"],
            service.Items.OfType<PlaceholderItem>().Select(p => p.Placeholder.Label));
        Assert.All(service.Variables, v => Assert.Equal("", v.Value));

        // Fill each Placeholder from a search narrowed to its own filters.
        var picked = new Dictionary<string, SearchHit>();
        foreach (var placeholder in service.Items.OfType<PlaceholderItem>().ToList())
        {
            var spec = placeholder.Placeholder;
            var hits = search.Search(new SearchQuery("", spec.KindFilter, spec.CategoryFilter));
            Assert.NotEmpty(hits);
            Assert.All(hits, h =>
            {
                Assert.True(spec.KindFilter is null || h.Kind == spec.KindFilter, spec.Label);
                Assert.True(spec.CategoryFilter is null || h.CategoryId == spec.CategoryFilter, spec.Label);
            });

            picked[spec.Label] = hits[0];
            service = ServiceItems.Replace(service, ShowItems.FillPlaceholder(placeholder, loaded.FindShow(hits[0].ShowId)!));
        }

        // The rotating liturgy offers only its Category (SVC-032).
        Assert.All(
            search.Search(new SearchQuery("", null, library.Categories.Load().Result.Value!.Categories.Single(c => c.Name == "Communion liturgy").Id)),
            h => Assert.StartsWith("Communion liturgy", h.Title));

        service = service with
        {
            Variables = [.. service.Variables.Select(v => v.Name switch
            {
                "preacher" => v with { Value = "Pastor Sam" },
                "sermonTitle" => v with { Value = "Light for the Path" },
                _ => v,
            })],
        };
        Assert.True(library.Services.Save(service, file.Stamp).Succeeded);

        // Everything is there after loading the Library again from disk.
        var again = LoadedLibrary.Load(new FolderLibrary(LibraryFolder));
        var saved = again.FindService(service.Id)!;
        Assert.Equal(service.Items.Length, saved.Items.Length);
        Assert.Empty(saved.Items.OfType<PlaceholderItem>());
        Assert.Equal(
            ["Opening song", "Hymn", "Communion liturgy", "Response song", "Sermon"],
            saved.Items.OfType<ShowReferenceItem>().Where(i => i.FilledFrom is not null).Select(i => i.FilledFrom!.Label));
        Assert.Equal(
            picked["Communion liturgy"].ShowId,
            saved.Items.OfType<ShowReferenceItem>().Single(i => i.FilledFrom?.Label == "Communion liturgy").ShowId);
        Assert.Equal("Pastor Sam", saved.Variables.Single(v => v.Name == "preacher").Value);
        Assert.Equal("Light for the Path", saved.Variables.Single(v => v.Name == "sermonTitle").Value);
        Assert.Equal("", saved.Variables.Single(v => v.Name == "catechismQuestion").Value);
    }
    [Fact]
    public void AS_01_SVC_036_sermon_slot_round_trip()
    {
        var library = new FolderLibrary(LibraryFolder);
        Assert.Empty(SampleLibrary.Write(library));
        var loaded = LoadedLibrary.Load(library);
        var drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "local")));
        var services = new ServiceOperations(library, loaded, drafts, _ => false, _ => false, _ => { });
        var created = Assert.IsType<ServiceResult.Done>(services.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Sunday 13 Dec", NextSunday));
        var file = library.Services.Load(created.ServiceId!.Value)!;
        var service = file.Result.Value!;
        var index = service.Items.ToList().FindIndex(i => i is PlaceholderItem { Placeholder.Label: "Sermon" });
        Assert.True(index >= 0);

        // New Show for this Service on "Sermon", then the week's words on its slide.
        var filled = ShowItems.FillWithNewShow((PlaceholderItem)service.Items[index], loaded.TemplateSet);
        var slide = Assert.Single(filled.LocalShow.Slides);
        var words = new RichText { Paragraphs = [new Paragraph { Inlines = [new TextRun { Text = "Light for the Path" }] }] };
        filled = filled with
        {
            LocalShow = filled.LocalShow with
            {
                Slides = [slide with { TextBoxes = [slide.TextBoxes[0] with { Content = words }, .. slide.TextBoxes.Skip(1)] }],
            },
        };
        service = ServiceItems.Replace(service, filled);
        Assert.True(library.Services.Save(service, file.Stamp).Succeeded);

        var saved = LoadedLibrary.Load(new FolderLibrary(LibraryFolder)).FindService(service.Id)!;
        var sermon = Assert.IsType<ShowCopyItem>(saved.Items[index]);
        Assert.Equal("Sermon", sermon.LocalShow.Title);
        Assert.Equal("Light for the Path", sermon.LocalShow.Slides[0].TextBoxes[0].Content.ToPlainText());

        // Save as Service Template gives the slot back, in the same place, and leaves nothing out (SVC-005).
        var made = ServiceCopying.ToTemplate(saved, "Sunday Morning (2)", loaded.FindShow);
        Assert.Empty(made.LeftOut);
        Assert.Equal(saved.Items.Length, made.Template.Items.Length);
        Assert.Equal("Sermon", Assert.IsType<PlaceholderItem>(made.Template.Items[index]).Placeholder.Label);
    }
}
