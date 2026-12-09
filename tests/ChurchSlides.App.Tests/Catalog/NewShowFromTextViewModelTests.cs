using ChurchSlides.App.Catalog;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Tests.Catalog;

/// <summary>The New Show from text dialog (C10.7 decision 9; IMP-003, SHOW-009).</summary>
public sealed class NewShowFromTextViewModelTests
{
    private static readonly Category Hymns = new() { Id = Id<Category>.New(), Name = "Hymns" };
    private static readonly Category Worship = new() { Id = Id<Category>.New(), Name = "Worship" };

    private readonly List<NewShowFromTextViewModel> created = [];

    private NewShowFromTextViewModel New(bool succeeds = true) => new([Hymns, Worship], Worship.Id, d =>
    {
        created.Add(d);
        return succeeds;
    });

    [Fact]
    public void IMP_003_the_preview_follows_the_text()
    {
        var vm = New();
        Assert.Empty(vm.Slides);
        Assert.Equal("0 slides", vm.SlideCount);

        vm.Text = "[Chorus]\nsing out\nthe day is new\n\nVerse 2";

        Assert.Equal(
            [new NewShowFromTextRow(1, "Chorus", SlideTitleColors.Automatic("Chorus")!.Hex, "sing out\nthe day is new"),
             new NewShowFromTextRow(2, "Verse 2", SlideTitleColors.Automatic("Verse")!.Hex, NewShowFromTextRow.NoText)],
            vm.Slides);
        Assert.Equal("2 slides", vm.SlideCount);

        vm.Text = "just one";

        Assert.Equal([new NewShowFromTextRow(1, "", null, "just one")], vm.Slides);
        Assert.Equal("1 slide", vm.SlideCount);
    }

    [Fact]
    public void IMP_003_the_songselect_title_fills_the_title_until_typed_over()
    {
        var vm = New();

        vm.Text = "Morning Song\n\nVerse 1\nwords";
        Assert.Equal("Morning Song", vm.Title);

        vm.Text = "Evening Song\n\nVerse 1\nwords";
        Assert.Equal("Evening Song", vm.Title);

        vm.Title = "My own";
        vm.Text = "Another\n\nVerse 1\nwords";
        Assert.Equal("My own", vm.Title);
    }

    [Fact]
    public void IMP_003_create_is_greyed_without_a_title_or_slides()
    {
        var vm = New();
        Assert.False(vm.CreateCommand.CanExecute(null));
        Assert.Equal(CatalogOperations.NoSlidesReason, vm.CreateReason);

        vm.Text = "Verse\nwords";
        Assert.False(vm.CreateCommand.CanExecute(null));
        Assert.Equal(CatalogOperations.EmptyTitleReason, vm.CreateReason);

        vm.Title = "Song";
        Assert.True(vm.CreateCommand.CanExecute(null));
        Assert.Null(vm.CreateReason);

        vm.Text = "   ";
        Assert.False(vm.CreateCommand.CanExecute(null));
    }

    [Fact]
    public void IMP_003_kind_is_song_first_and_the_category_is_the_preset()
    {
        var vm = New();

        Assert.Equal(ShowKind.Song, vm.Kind);
        Assert.Same(Worship, vm.Category);

        vm.IsPresentation = true;

        Assert.False(vm.IsSong);
        Assert.Equal(ShowKind.Presentation, vm.Kind);
    }

    [Fact]
    public void IMP_003_create_closes_only_when_it_worked()
    {
        var failing = New(succeeds: false);
        var closed = 0;
        failing.Created += () => closed++;
        failing.Text = "words";
        failing.Title = "T";

        failing.CreateCommand.Execute(null);

        Assert.Equal([failing], created);
        Assert.Equal(0, closed);

        var working = New();
        working.Created += () => closed++;
        working.Text = "words";
        working.Title = "T";

        working.CreateCommand.Execute(null);

        Assert.Equal(1, closed);
    }
}
