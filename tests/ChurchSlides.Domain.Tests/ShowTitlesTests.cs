using System.Collections.Immutable;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>A Show Reference keeps its Show's title so a missing Show can still be named (C10.1 decisions 2 and 3).</summary>
public class ShowTitlesTests
{
    private static readonly DateOnly Date = new(2027, 1, 3);

    private static Func<Id<Show>, Show?> Finds(params Show[] shows) => id => shows.FirstOrDefault(s => s.Id == id);

    [Fact]
    public void SVC_026_adding_or_filling_keeps_the_Show_title()
    {
        var song = SampleData.Song();
        var placeholder = new PlaceholderItem { Id = I<ServiceItem>(1), Placeholder = new PlaceholderSpec { Label = "Opening song" } };

        Assert.Equal(song.Title, ShowItems.AddReference(song).ShowTitle);
        Assert.Equal(song.Title, ShowItems.FillPlaceholder(placeholder, song).ShowTitle);
    }

    [Fact]
    public void SVC_026_revert_and_reset_keep_the_title()
    {
        var song = SampleData.Song();
        var copy = ShowCopying.Fork(new ShowReferenceItem { Id = I<ServiceItem>(1), ShowId = song.Id }, song);
        var renamed = song with { Title = "Renamed" };

        Assert.Equal("Renamed", ShowCopying.Revert(copy, renamed).ShowTitle);
        Assert.Equal("Renamed", SkipRules.ResetToCatalog(new ShowReferenceItem { Id = I<ServiceItem>(1), ShowId = song.Id, ShowTitle = "Old" }, renamed).ShowTitle);
    }

    [Fact]
    public void SVC_026_refresh_updates_found_Shows_and_keeps_missing_ones()
    {
        var song = SampleData.Song();
        ServiceItem[] items =
        [
            new ShowReferenceItem { Id = I<ServiceItem>(1), ShowId = song.Id, ShowTitle = "Old title" },
            new ShowReferenceItem { Id = I<ServiceItem>(2), ShowId = I<Show>(99), ShowTitle = "Amazing Grace" },
            new ShowReferenceItem { Id = I<ServiceItem>(3), ShowId = I<Show>(98) },
            new PlaceholderItem { Id = I<ServiceItem>(4), Placeholder = new PlaceholderSpec { Label = "Song" } },
        ];

        var refreshed = ShowTitles.Refresh([.. items], Finds(song));

        Assert.Equal(song.Title, ((ShowReferenceItem)refreshed[0]).ShowTitle);
        Assert.Equal("Amazing Grace", ((ShowReferenceItem)refreshed[1]).ShowTitle);
        Assert.Null(((ShowReferenceItem)refreshed[2]).ShowTitle);
        Assert.Same(items[3], refreshed[3]);
    }

    [Fact]
    public void SVC_026_refresh_returns_the_same_items_when_every_title_is_current()
    {
        var song = SampleData.Song();
        ImmutableArray<ServiceItem> items = [ShowItems.AddReference(song)];

        Assert.Equal(items, ShowTitles.Refresh(items, Finds(song)));
    }

    [Fact]
    public void SVC_026_duplicate_and_save_as_Service_Template_keep_the_title()
    {
        var song = SampleData.Song();
        var copy = ShowCopying.Fork(new ShowReferenceItem { Id = I<ServiceItem>(1), ShowId = song.Id }, song);
        var service = ServiceWith() with
        {
            Items =
            [
                new ShowReferenceItem { Id = I<ServiceItem>(2), ShowId = I<Show>(99), ShowTitle = "Amazing Grace" },
                copy,
            ],
        };

        var duplicate = ServiceCopying.Duplicate(service, "Copy", Date);
        var template = ServiceCopying.ToTemplate(service, "Template", Finds(song)).Template;
        var fromTemplate = ServiceCopying.FromTemplate(template, "New", Date);

        Assert.Equal("Amazing Grace", ((ShowReferenceItem)duplicate.Items[0]).ShowTitle);
        Assert.Equal(["Amazing Grace", song.Title], template.Items.Cast<ShowReferenceItem>().Select(r => r.ShowTitle));
        Assert.Equal(["Amazing Grace", song.Title], fromTemplate.Items.Cast<ShowReferenceItem>().Select(r => r.ShowTitle));
    }
}
