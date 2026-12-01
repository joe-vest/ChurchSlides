using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Drafts and Save for the Template editor (C3.1a decision 3; SAFE-001, SAFE-002, LIB-006).</summary>
public sealed class TemplateEditSessionTests : IDisposable
{
    private readonly TestLibrary lib = new TestLibrary().With(Template());
    private readonly FakeClock clock = new();
    private readonly List<Template> saved = [];
    private readonly FileDraftStore drafts;
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", "local-" + Guid.NewGuid().ToString("N"));

    public TemplateEditSessionTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private TemplateEditSession Open() =>
        TemplateEditSession.Open(lib.Library, LoadedLibrary.Load(lib.Library), drafts, TemplateId, clock, saved.Add, out var problem)
        ?? throw new InvalidOperationException(problem);

    private Template OnDisk() => lib.Library.Templates.Load(TemplateId)!.Result.Value!;

    private static Template Blue(Template t) =>
        TemplateEditing.SetBackground(t, new Background { Kind = MediaKind.SolidColor, ColorHex = "#0000FF" }).Template;

    [Fact]
    public void Opening_a_missing_template_gives_a_problem()
    {
        var session = TemplateEditSession.Open(lib.Library, LoadedLibrary.Load(lib.Library), drafts, I<Template>(9), clock, null, out var problem);

        Assert.Null(session);
        Assert.Contains("Template", problem);
    }

    [Fact]
    public void SAFE_001_edits_go_to_a_draft_and_not_to_the_file()
    {
        var session = Open();

        session.Change(Blue(session.Draft));
        clock.Now += EditSession<Template>.AutosaveInterval;
        session.AutosaveIfDue();

        Assert.True(session.IsDirty);
        Assert.Equal("#000000", OnDisk().Background.ColorHex);
        Assert.Contains("#0000FF", drafts.Load(DraftKind.Template, TemplateId.Value)!.Text);
    }

    [Fact]
    public void SAFE_001_a_found_draft_is_offered_on_opening()
    {
        var first = Open();
        first.Change(Blue(first.Draft));
        first.AutosaveNow();

        var second = Open();

        Assert.Equal("#0000FF", second.FoundDraft?.Background.ColorHex);
        second.RestoreDraft();
        Assert.True(second.IsDirty);
    }

    [Fact]
    public void LIB_006_save_writes_the_file_and_calls_back()
    {
        var session = Open();
        session.Change(Blue(session.Draft));

        Assert.IsType<EditSaveResult.Saved>(session.Save());

        Assert.Equal("#0000FF", OnDisk().Background.ColorHex);
        Assert.Equal("#0000FF", Assert.Single(saved).Background.ColorHex);
        Assert.Null(drafts.Load(DraftKind.Template, TemplateId.Value));
    }

    [Fact]
    public void LIB_006_a_file_changed_on_disk_gives_changed_elsewhere_and_save_as_copy_writes_a_new_template()
    {
        var session = Open();
        session.Change(Blue(session.Draft));
        lib.Elsewhere(Template() with { Name = "Changed elsewhere" });

        Assert.IsType<EditSaveResult.ChangedElsewhere>(session.Save());
        Assert.IsType<EditSaveResult.Saved>(session.SaveAsCopy());

        Assert.NotEqual(TemplateId, session.Draft.Id);
        Assert.Equal("Plain (copy)", session.Draft.Name);
        Assert.Equal("Changed elsewhere", OnDisk().Name);
        Assert.Equal("#0000FF", lib.Library.Templates.Load(session.Draft.Id)!.Result.Value!.Background.ColorHex);
    }
}
