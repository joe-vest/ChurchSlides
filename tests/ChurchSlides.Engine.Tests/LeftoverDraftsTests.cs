using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>SAFE-004: the drafts waiting at startup, for the Home notice (C9.1 decision 4).</summary>
public sealed class LeftoverDraftsTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private readonly TestLibrary lib = new();
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;

    public LeftoverDraftsTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static readonly ServiceTemplate Morning = new() { Id = I<ServiceTemplate>(7), Name = "Morning" };

    private void Draft<T>(DraftKind kind, Id<T> id, T value) where T : class =>
        Assert.True(drafts.Save(kind, id.Value, VersionedFile.Serialize(value), null).Succeeded);

    private LeftoverDraftsResult Find() => LeftoverDrafts.Find(drafts, LoadedLibrary.Load(lib.Library));

    [Fact]
    public void SAFE_004_lists_drafts_that_differ_from_the_library()
    {
        var show = Show(10, 1);
        lib.With(Template(), show);
        Draft(DraftKind.Show, show.Id, show with { Title = "Amazing Grace (edited)" });

        var found = Find();

        Assert.Equal([new LeftoverDraft(DraftKind.Show, show.Id.Value, "Show 10")], found.Waiting);
        Assert.Empty(found.Gone);
        Assert.Empty(found.Problems);
    }

    [Fact]
    public void SAFE_004_skips_drafts_equal_to_the_file_or_whose_object_is_gone()
    {
        var show = Show(10, 1);
        lib.With(Template(), show);
        Draft(DraftKind.Show, show.Id, show); // the same as the file
        Draft(DraftKind.Show, I<Show>(11), Show(11, 1) with { Title = "Deleted" }); // no such Show
        Directory.CreateDirectory(Path.Combine(localRoot, "drafts", "service"));
        File.WriteAllText(Path.Combine(localRoot, "drafts", "service", I<Service>(5) + ".json"), "{ damaged");

        var found = Find();

        Assert.Empty(found.Waiting);
        Assert.Equal([$"show/{I<Show>(11)}.json"], found.Gone);
        Assert.Single(found.Problems);
        Assert.NotNull(drafts.Load(DraftKind.Show, I<Show>(11).Value)); // left in place
    }

    [Fact]
    public void SAFE_004_lists_every_kind()
    {
        var show = Show(10, 1);
        var service = Service(3, Day, Ref(100, 10));
        var template = Template();
        lib.With(template, show, service, Morning);
        Draft(DraftKind.Show, show.Id, show with { Title = "B" });
        Draft(DraftKind.Service, service.Id, service with { Name = "Sunday 6 Dec" });
        Draft(DraftKind.Template, template.Id, template with { Name = "Plain 2" });
        Draft(DraftKind.ServiceTemplate, Morning.Id, Morning with { Name = "Evening" });

        var found = Find();

        Assert.Equal(
            [
                new LeftoverDraft(DraftKind.Show, show.Id.Value, "Show 10"),
                new LeftoverDraft(DraftKind.Service, service.Id.Value, "Service 3"),
                new LeftoverDraft(DraftKind.Template, template.Id.Value, "Plain"),
                new LeftoverDraft(DraftKind.ServiceTemplate, Morning.Id.Value, "Morning"),
            ],
            found.Waiting);
    }
}
