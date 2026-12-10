using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Check;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.Acceptance.Tests;

/// <summary>
/// AS-01's second half and AS-02 on the sample Library (C9.4): the whole Sunday Service is built at home (Placeholders
/// filled through the search except "Response song", Variables set, the Scripture slot filled with <c>Rom 8:28-39</c>),
/// then the Library folder is copied to a second folder, as Drive would sync it, and opened there.
/// </summary>
public sealed class SundayServiceTests : IDisposable
{
    private const string LeftUnfilled = "Response song";

    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesAcceptance", Guid.NewGuid().ToString("N"));

    private string Home => Path.Combine(root, "Home");

    private string Church => Path.Combine(root, "Church");

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    [Fact]
    public void AS_01_the_service_built_at_home_opens_complete_from_a_synced_copy_of_the_Library()
    {
        var id = BuildAtHome();
        CopyFolder(Home, Church);

        var library = new FolderLibrary(Church);
        var loaded = LoadedLibrary.Load(library);
        var service = loaded.FindService(id)!;
        Assert.NotNull(service);

        // Every media file the Service needs is found under the church's own folder (LIB-003: no absolute paths).
        var looked = new List<LibraryRelativePath>();
        var input = CheckInput.For(service, loaded) with
        {
            MediaExists = path =>
            {
                looked.Add(path);
                return File.Exists(path.ResolveUnder(library.Layout.Root));
            },
        };
        var warnings = ServiceCheck.Run(input);

        Assert.NotEmpty(looked);
        Assert.DoesNotContain(warnings, w => w.Rule is CheckRules.MissingMedia or CheckRules.MissingShow or CheckRules.ScriptureBible
            or CheckRules.ScriptureSlides or CheckRules.Template or CheckRules.Library);
        Assert.Equal([LeftUnfilled], warnings.Where(w => w.Rule == CheckRules.Placeholder)
            .Select(w => service.Items.OfType<PlaceholderItem>().Single(p => p.Id == w.ItemId).Placeholder.Label));
        Assert.Equal("Pastor Sam", service.Variables.Single(v => v.Name == "preacher").Value);
        Assert.Equal("Light for the Path", service.Variables.Single(v => v.Name == "sermonTitle").Value);
        Assert.Equal("Romans 8:28–39", service.Items.OfType<ScriptureItem>().Single().Generated!.Title);

        // Nothing in the Library names the home folder.
        Assert.All(Directory.EnumerateFiles(Church, "*.json", SearchOption.AllDirectories),
            f => Assert.DoesNotContain(Home.Replace("\\", "\\\\", StringComparison.Ordinal), File.ReadAllText(f), StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AS_02_next_from_the_first_slide_crosses_the_whole_sunday_service_and_stops_at_the_end()
    {
        var id = BuildAtHome();
        var loaded = LoadedLibrary.Load(new FolderLibrary(Home));
        var service = loaded.FindService(id)!;
        var sequence = ServiceSequence.Build(service, loaded.FindShow);

        // The Service has what AS-02 must pass over: Skipped slides and an unfilled Placeholder.
        Assert.Contains(sequence.Items.SelectMany(i => i.Slides), s => s.IsSkipped);
        Assert.Contains(sequence.Items, i => i.Status == SequenceItemStatus.UnfilledPlaceholder);
        var expected = sequence.All.Where(r => sequence.Find(r)!.IsDisplayable).ToList();

        var session = new PresentationSession(service, loaded.FindShow, () => loaded.Settings.Timers, e => throw e, new FixedClock());
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        var visited = new List<SlideRef> { session.State.Current!.Value };
        while (session.State.NextSlide is not null)
        {
            session.Next(CommandOrigin.Operator);
            visited.Add(session.State.Current!.Value);
        }

        session.Next(CommandOrigin.Operator);

        Assert.Equal(expected, visited);
        Assert.Equal(expected[^1], session.State.Current);
        Assert.True(session.State.IsPresenting);
    }

    /// <summary>AS-01 at home, as <see cref="SundayBuildTests"/> and <see cref="AS01_ScriptureSlotTests"/> do it step by step.</summary>
    private Id<Service> BuildAtHome()
    {
        var library = new FolderLibrary(Home);
        Assert.Empty(SampleLibrary.Write(library));
        var loaded = LoadedLibrary.Load(library);
        var search = new CatalogSearch();
        search.Load(library);
        var drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "HomeLocal")));
        var services = new ServiceOperations(library, loaded, drafts, _ => false, _ => false, _ => { });
        var created = Assert.IsType<ServiceResult.Done>(services.CreateFromTemplate(SampleLibrary.ServiceTemplateId, "Sunday 13 Dec", new DateOnly(2026, 12, 13)));
        var file = library.Services.Load(created.ServiceId!.Value)!;
        var service = file.Result.Value!;

        foreach (var placeholder in service.Items.OfType<PlaceholderItem>().Where(p => p.Placeholder.Label != LeftUnfilled).ToList())
        {
            var hit = search.Search(new SearchQuery("", placeholder.Placeholder.KindFilter, placeholder.Placeholder.CategoryFilter))[0];
            service = ServiceItems.Replace(service, ShowItems.FillPlaceholder(placeholder, loaded.FindShow(hit.ShowId)!));
        }

        var sources = ScriptureSources.For(loaded, library.Layout, Path.Combine(root, "HomeLocal", "cache"), _ => []);
        var reading = ScriptureItems.SetReference(service.Items.OfType<ScriptureItem>().Single(), "Rom 8:28-39", sources);
        Assert.Null(reading.Error);
        service = ServiceItems.Replace(service, reading.Item);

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
        return service.Id;
    }

    private static void CopyFolder(string from, string to)
    {
        foreach (var path in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, path));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(path, target);
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 12, 13, 9, 30, 0, TimeSpan.Zero);
    }
}
