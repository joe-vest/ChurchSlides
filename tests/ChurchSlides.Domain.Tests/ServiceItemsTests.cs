using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Service editor's item list operations (C2.5a; SVC-002).</summary>
public class ServiceItemsTests
{
    private static ShowReferenceItem Item(int n) => new() { Id = I<ServiceItem>(n), ShowId = I<Show>(n) };

    private static Service WithItems(params int[] items) => ServiceWith() with { Items = [.. items.Select(Item)] };

    private static int[] Order(Service service) => [.. service.Items.Select(i => int.Parse(i.Id.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture))];

    [Fact]
    public void SVC_002_insert_after_the_selected_item()
    {
        var service = ServiceItems.Insert(WithItems(1, 2, 3), 1, Item(9));

        Assert.Equal([1, 9, 2, 3], Order(service));
    }

    [Fact]
    public void SVC_002_insert_at_the_end_and_into_an_empty_service()
    {
        Assert.Equal([1, 2, 9], Order(ServiceItems.Insert(WithItems(1, 2), 2, Item(9))));
        Assert.Equal([9], Order(ServiceItems.Insert(WithItems(), 0, Item(9))));
    }

    [Fact]
    public void SVC_002_insert_outside_the_list_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ServiceItems.Insert(WithItems(1), 2, Item(9)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ServiceItems.Insert(WithItems(1), -1, Item(9)));
    }

    [Fact]
    public void SVC_002_remove_keeps_the_others_in_order()
    {
        var service = ServiceItems.Remove(WithItems(1, 2, 3), I<ServiceItem>(2));

        Assert.Equal([1, 3], Order(service));
    }

    [Fact]
    public void SVC_002_removing_an_unknown_item_changes_nothing()
    {
        var before = WithItems(1, 2);

        Assert.Same(before, ServiceItems.Remove(before, I<ServiceItem>(9)));
    }

    [Fact]
    public void SVC_002_move_puts_the_item_at_the_target()
    {
        Assert.Equal([2, 3, 1], Order(ServiceItems.Move(WithItems(1, 2, 3), 0, 2)));
        Assert.Equal([3, 1, 2], Order(ServiceItems.Move(WithItems(1, 2, 3), 2, 0)));
    }

    [Fact]
    public void SVC_002_move_past_either_end_does_nothing()
    {
        var before = WithItems(1, 2, 3);

        Assert.Same(before, ServiceItems.Move(before, 0, -1));
        Assert.Same(before, ServiceItems.Move(before, 2, 3));
        Assert.Same(before, ServiceItems.Move(before, 1, 1));
    }

    [Fact]
    public void SVC_002_replace_keeps_the_position()
    {
        var changed = Item(2) with { SkippedSlideIds = [S(5)] };

        var service = ServiceItems.Replace(WithItems(1, 2, 3), changed);

        Assert.Equal([1, 2, 3], Order(service));
        Assert.Equal(S(5), Assert.Single(((ShowItem)service.Items[1]).SkippedSlideIds));
    }

    [Fact]
    public void SVC_002_replace_can_change_the_form_of_the_item()
    {
        var copy = new ShowCopyItem { Id = I<ServiceItem>(2), LocalShow = Verses(1), OriginShowId = I<Show>(2) };

        var service = ServiceItems.Replace(WithItems(1, 2), copy);

        Assert.IsType<ShowCopyItem>(service.Items[1]);
    }

    [Fact]
    public void SVC_002_replacing_an_unknown_item_throws()
    {
        Assert.Throws<ArgumentException>(() => ServiceItems.Replace(WithItems(1), Item(9)));
    }

    [Fact]
    public void SVC_002_a_new_placeholder_has_a_new_id_and_a_trimmed_label()
    {
        var spec = new PlaceholderSpec { Label = "  Offering song ", KindFilter = ShowKind.Song };
        var a = ServiceItems.NewPlaceholder(spec);
        var b = ServiceItems.NewPlaceholder(spec);

        Assert.Equal("Offering song", a.Placeholder.Label);
        Assert.Equal(ShowKind.Song, a.Placeholder.KindFilter);
        Assert.NotEqual(a.Id, b.Id);
        Assert.Throws<ArgumentException>(() => ServiceItems.NewPlaceholder(new PlaceholderSpec { Label = "  " }));
    }

    [Fact]
    public void SVC_031_edit_placeholder_keeps_the_id_and_actions()
    {
        var item = ServiceItems.NewPlaceholder(new PlaceholderSpec { Label = "Hymn" }) with
        {
            Actions = [new TriggeredAction { Trigger = new ShowEnded(), Commands = [new StopAudio()] }],
        };

        var edited = ServiceItems.EditPlaceholder(item, new PlaceholderSpec { Label = " Closing hymn ", CategoryFilter = I<Category>(2) });

        Assert.Equal(item.Id, edited.Id);
        Assert.Equal(item.Actions, edited.Actions);
        Assert.Equal("Closing hymn", edited.Placeholder.Label);
        Assert.Equal(I<Category>(2), edited.Placeholder.CategoryFilter);
    }

    [Fact]
    public void SVC_031_fill_keeps_position()
    {
        var placeholder = ServiceItems.NewPlaceholder(new PlaceholderSpec { Label = "Hymn" });
        var service = ServiceItems.Insert(WithItems(1, 2), 1, placeholder);

        var filled = ServiceItems.Replace(service, ShowItems.FillPlaceholder(placeholder, SampleData.SmallPresentation()));

        Assert.Equal(service.Items.Select(i => i.Id), filled.Items.Select(i => i.Id));
        Assert.IsType<ShowReferenceItem>(filled.Items[1]);
    }
}
