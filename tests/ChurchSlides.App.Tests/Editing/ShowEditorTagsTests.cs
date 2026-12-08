using ChurchSlides.App.Editing;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Rendering.Tests;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using ChurchSlides.Storage.Samples;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>The Details tab's Tags row (C10.2b decision 10, CAT-008) on the sample's Amazing Grace (tagged Communion).</summary>
public sealed class ShowEditorTagsTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-tags-" + Guid.NewGuid().ToString("N"));
    private readonly FolderLibrary library;
    private readonly FileDraftStore drafts;

    public ShowEditorTagsTests()
    {
        library = new FolderLibrary(Path.Combine(root, "Library"));
        Assert.Empty(SampleLibrary.Write(library));
        drafts = new FileDraftStore(new LocalDataPaths(Path.Combine(root, "Local")));
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);
    }

    private void Run(Action<ShowEditorViewModel> test) => Sta.Run(() =>
    {
        var loaded = LoadedLibrary.Load(library);
        var search = new CatalogSearch();
        search.Load(loaded.Shows);
        var session = ShowEditSession.Open(library, drafts, SampleLibrary.AmazingGraceId, new FixedClock(), null, out var problem)
                      ?? throw new InvalidOperationException(problem);
        test(new ShowEditorViewModel(new CatalogShowTarget(session), loaded, new FakePrompts(), tagsInUse: search.Tags));
    });

    [Fact]
    public void CAT_008_typing_a_tag_and_Enter_adds_it_as_one_undo_step() => Run(vm =>
    {
        Assert.Equal(["Communion"], vm.Tags);

        vm.TagText = "  easter   sunday ";
        vm.AddTag();

        Assert.Equal(["Communion", "easter sunday"], vm.Tags);
        Assert.Equal("", vm.TagText);
        Assert.True(vm.IsDirty);

        vm.Undo();
        Assert.Equal(["Communion"], vm.Tags);
        Assert.False(vm.CanUndo);
    });

    [Fact]
    public void CAT_008_a_comma_adds_the_tag() => Run(vm =>
    {
        vm.TagText = "morning, Le";

        Assert.Equal(["Communion", "Morning"], vm.Tags); // the spelling in use
        Assert.Equal(" Le", vm.TagText);

        vm.TagText = " Lent,";
        Assert.Equal(["Communion", "Lent", "Morning"], vm.Tags);
        Assert.Equal("", vm.TagText);
    });

    [Fact]
    public void CAT_008_suggestions_come_from_tags_in_use_not_on_the_Show() => Run(vm =>
    {
        Assert.Empty(vm.TagSuggestions);

        vm.TagText = "o";
        Assert.Equal(["Morning"], vm.TagSuggestions); // Communion is already on the Show
        Assert.True(vm.HasTagSuggestions);

        vm.TagText = "MÓR";
        Assert.Equal(["Morning"], vm.TagSuggestions);
        Assert.Null(vm.SelectedSuggestion);

        vm.MoveSuggestion(1);
        Assert.Equal("Morning", vm.SelectedSuggestion);
        vm.AddTag();

        Assert.Equal(["Communion", "Morning"], vm.Tags);
        Assert.Empty(vm.TagSuggestions);

        vm.TagText = "xyz";
        Assert.False(vm.HasTagSuggestions);
    });

    [Fact]
    public void CAT_008_Up_from_the_first_suggestion_goes_back_to_the_typed_text() => Run(vm =>
    {
        vm.TagText = "morn";
        vm.MoveSuggestion(1);
        vm.MoveSuggestion(-1);
        Assert.Null(vm.SelectedSuggestion);

        vm.AddTag();
        Assert.Equal(["Communion", "morn"], vm.Tags); // the typed text, not the suggestion
    });

    [Fact]
    public void CAT_008_removing_a_tag_is_one_undo_step() => Run(vm =>
    {
        vm.RemoveTag("communion");
        Assert.Empty(vm.Tags);

        vm.Undo();
        Assert.Equal(["Communion"], vm.Tags);
        Assert.False(vm.CanUndo);
    });
}
