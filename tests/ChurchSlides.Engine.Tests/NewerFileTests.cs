using System.Text.Json.Nodes;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>
/// LIB-004 as reworded in C11.2d (decision 12): a file from a newer version is never changed, and opening it in an
/// editor shows a message instead. Presenting it is covered by the loading tests in Storage.
/// </summary>
public sealed class NewerFileTests : IDisposable
{
    private readonly TestLibrary lib = new TestLibrary().With(Template(), Show(1, 1), Service(1, new DateOnly(2026, 12, 6), Ref(1, 1)));
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;

    public NewerFileTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    /// <summary>Raises the schema version of the file with Id 1 in <paramref name="folder"/> by one and returns its path.</summary>
    private string MakeNewer(string folder)
    {
        var path = Path.Combine(lib.Root, folder, I<object>(1) + ".json");
        var file = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        file["schemaVersion"] = file["schemaVersion"]!.GetValue<int>() + 1;
        File.WriteAllText(path, file.ToJsonString());
        return path;
    }

    private static void AssertRefused(object? session, string? problem, string noun)
    {
        Assert.Null(session);
        Assert.Equal($"The {noun} was saved by a newer version of ChurchSlides and can't be edited by this one.", problem);
    }

    [Fact]
    public void LIB_004_a_newer_file_cant_be_opened_in_any_editor_and_isnt_written()
    {
        var clock = new FixedClock();
        var paths = new[] { "shows", "services", "templates" }.Select(MakeNewer).ToList();
        var before = paths.Select(File.ReadAllBytes).ToList();

        AssertRefused(ShowEditSession.Open(lib.Library, drafts, I<Show>(1), clock, null, out var showProblem), showProblem, "Show");
        AssertRefused(ServiceEditSession.Open(lib.Library, drafts, I<Service>(1), clock, null, _ => null, out var serviceProblem), serviceProblem, "Service");
        AssertRefused(TemplateEditSession.Open(lib.Library, LoadedLibrary.Load(lib.Library), drafts, TemplateId, clock, null, out var templateProblem), templateProblem, "Template");

        Assert.Equal(before, paths.Select(File.ReadAllBytes).ToList());
        Assert.Empty(Directory.Exists(localRoot) ? Directory.EnumerateFiles(localRoot, "*", SearchOption.AllDirectories) : []);
    }
}
