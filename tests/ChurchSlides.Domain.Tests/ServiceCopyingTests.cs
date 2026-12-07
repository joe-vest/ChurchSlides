using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Serialization;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

public class ServiceCopyingTests
{
    private static readonly DateOnly Date = new(2027, 1, 3);

    private static ServiceTemplate TemplateWithItemAction()
    {
        var template = SampleData.ServiceTemplate();
        var first = template.Items[0] with
        {
            Actions = [new TriggeredAction { Trigger = new ShowEnded(), Commands = [new GoToItem { ItemId = I<ServiceItem>(202) }] }],
        };
        return template with { Items = template.Items.SetItem(0, first) };
    }

    // ---- From a Service Template (SVC-030, SVC-035, VAR-004, AS-04) ------------------------

    [Fact]
    public void SVC_030_a_new_service_gets_new_item_ids_and_the_templates_content()
    {
        var template = SampleData.ServiceTemplate();
        var service = ServiceCopying.FromTemplate(template, "Sunday 3 Jan", Date);

        Assert.NotEqual(Id<Service>.New(), service.Id);
        Assert.False(service.Id.IsEmpty);
        Assert.Equal("Sunday 3 Jan", service.Name);
        Assert.Equal(Date, service.Date);
        Assert.Equal(template.Id, service.CreatedFromServiceTemplateId);

        Assert.Equal(template.Items.Length, service.Items.Length);
        Assert.Empty(template.Items.Select(i => i.Id).Intersect(service.Items.Select(i => i.Id)));
        Assert.Equal(template.Items.Select(i => i.GetType()), service.Items.Select(i => i.GetType()));
        Assert.Equal("Opening song", ((PlaceholderItem)service.Items[0]).Placeholder.Label);
    }

    [Fact]
    public void VAR_004_variables_are_copied_with_their_default_values()
    {
        var service = ServiceCopying.FromTemplate(SampleData.ServiceTemplate(), "x", Date);

        var variable = Assert.Single(service.Variables);
        Assert.Equal("preacher", variable.Name);
        Assert.Equal("TBD", variable.Value);
    }

    [Fact]
    public void AS_04_a_timer_expiry_jump_points_at_an_item_that_exists_in_the_new_service()
    {
        var template = SampleData.ServiceTemplate(); // TimerExpired(ServiceStart) -> GoToItem(item 201)
        var service = ServiceCopying.FromTemplate(template, "x", Date);

        var jump = Assert.IsType<GoToItem>(Assert.Single(Assert.Single(service.Actions).Commands));
        Assert.Equal(service.Items[1].Id, jump.ItemId);
        Assert.NotEqual(I<ServiceItem>(201), jump.ItemId);
    }

    [Fact]
    public void ACT_002_item_level_actions_are_copied_and_retargeted()
    {
        var service = ServiceCopying.FromTemplate(TemplateWithItemAction(), "x", Date);

        var action = Assert.Single(service.Items[0].Actions);
        Assert.Equal(service.Items[2].Id, Assert.IsType<GoToItem>(Assert.Single(action.Commands)).ItemId);
    }

    [Fact]
    public void ACT_002_a_service_level_go_to_slide_in_an_item_follows_the_new_item_id()
    {
        var template = SampleData.ServiceTemplate();
        var slide = I<Slide>(7);
        var jump = new TriggeredAction
        {
            Trigger = new ServiceStarted(),
            Commands = [new GoToSlide { Target = new SlideTarget(slide, template.Items[1].Id) }, new GoToSlide { Target = new SlideTarget(slide) }],
        };

        var service = ServiceCopying.FromTemplate(template with { Actions = [jump] }, "x", Date);

        var targets = Assert.Single(service.Actions).Commands.Cast<GoToSlide>().Select(g => g.Target).ToList();
        Assert.Equal(new SlideTarget(slide, service.Items[1].Id), targets[0]);
        Assert.Equal(new SlideTarget(slide), targets[1]); // "within this Show" stays so
    }

    [Fact]
    public void SVC_035_the_template_is_never_changed_by_creating_or_editing_a_service()
    {
        var template = TemplateWithItemAction();
        var before = VersionedFile.Serialize(template);

        _ = ServiceCopying.FromTemplate(template, "x", Date);
        _ = ServiceCopying.FromTemplate(template, "y", Date);

        Assert.Equal(before, VersionedFile.Serialize(template));
    }

    [Fact]
    public void Two_services_from_the_same_template_do_not_share_ids()
    {
        var template = SampleData.ServiceTemplate();
        var a = ServiceCopying.FromTemplate(template, "a", Date);
        var b = ServiceCopying.FromTemplate(template, "b", Date);

        Assert.NotEqual(a.Id, b.Id);
        Assert.Empty(a.Items.Select(i => i.Id).Intersect(b.Items.Select(i => i.Id)));
    }

    // ---- Duplicate service (SVC-003) -------------------------------------------------------

    [Fact]
    public void SVC_003_a_duplicate_service_gets_new_item_ids_and_retargeted_actions()
    {
        var original = SampleData.Service();
        var copy = ServiceCopying.Duplicate(original, "Copy", Date);

        var json = VersionedFile.Serialize(copy);
        foreach (var item in original.Items)
            Assert.DoesNotContain(item.Id.ToString(), json);

        var goTo = copy.Actions[0].Commands.OfType<GoToItem>().Single();
        Assert.Equal(copy.Items[2].Id, goTo.ItemId); // was item 102, the third item

        var slideInItem = copy.Actions[0].Commands.OfType<GoToSlide>().First().Target;
        Assert.Equal(copy.Items[0].Id, slideInItem.ItemId); // was item 100
        Assert.Equal(SampleData.Verse1, slideInItem.SlideId); // slide IDs belong to the Show and are unchanged

        Assert.Equal(copy.Items[1].Id, Assert.IsType<GoToItem>(copy.Actions[1].Commands[0]).ItemId); // was item 101
    }

    [Fact]
    public void SVC_003_a_duplicate_has_no_mode_so_starts_in_rehearse_and_keeps_variables_and_local_copies()
    {
        var original = SampleData.Service(); // Live
        var copy = ServiceCopying.Duplicate(original, "Copy", Date);

        Assert.DoesNotContain("\"mode\"", VersionedFile.Serialize(copy)); // no mode: Rehearse comes from the absent state file
        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal("Copy", copy.Name);
        Assert.Equal(Date, copy.Date);
        Assert.Equal(original.CreatedFromServiceTemplateId, copy.CreatedFromServiceTemplateId);
        Assert.Equal("Pastor Sam", copy.Variables.Single(v => v.Name == "preacher").Value);
        Assert.Same(((ShowCopyItem)original.Items[1]).LocalShow, ((ShowCopyItem)copy.Items[1]).LocalShow);
    }

    [Fact]
    public void SVC_003_item_level_actions_on_a_duplicate_follow_the_new_item_ids()
    {
        var original = ServiceCopying.FromTemplate(TemplateWithItemAction(), "x", Date);
        var copy = ServiceCopying.Duplicate(original, "y", Date);

        var jump = Assert.IsType<GoToItem>(Assert.Single(Assert.Single(copy.Items[0].Actions).Commands));
        Assert.Equal(copy.Items[2].Id, jump.ItemId);
    }

    [Fact]
    public void Duplicating_leaves_the_original_service_unchanged()
    {
        var original = SampleData.Service();
        var before = VersionedFile.Serialize(original);

        _ = ServiceCopying.Duplicate(original, "Copy", Date);

        Assert.Equal(before, VersionedFile.Serialize(original));
    }

    // ---- Save as Service Template (SVC-005, SVC-030, VAR-004) ------------------------------

    private static readonly PlaceholderSpec OpeningSong = new() { Label = "Opening song", CategoryFilter = I<Category>(2), KindFilter = ShowKind.Song };

    private static int N<T>(Id<T> id) => int.Parse(id.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture);

    private static Show Catalog(int n) => SampleData.SmallPresentation() with { Id = I<Show>(n) };

    private static ServiceTemplate ToTemplate(Service service, params int[] catalogShows) =>
        ServiceCopying.ToTemplate(service, "Sunday Morning", id => catalogShows.Contains(N(id)) ? Catalog(N(id)) : null).Template;

    [Fact]
    public void SVC_005_a_filled_placeholder_becomes_a_placeholder_again()
    {
        var item = new ShowReferenceItem
        {
            Id = I<ServiceItem>(1),
            ShowId = I<Show>(5),
            FilledFrom = OpeningSong,
            TemplateOverrideId = I<Template>(4),
            Actions = [new TriggeredAction { Trigger = new ShowEnded(), Commands = [new StopAudio()] }],
        };
        var template = ToTemplate(SampleData.Service() with { Items = [item], Actions = [] }, 5);

        var placeholder = Assert.IsType<PlaceholderItem>(Assert.Single(template.Items));
        Assert.Equal(OpeningSong, placeholder.Placeholder);
        Assert.Equal(item.TemplateOverrideId, placeholder.TemplateOverrideId);
        Assert.IsType<StopAudio>(Assert.Single(Assert.Single(placeholder.Actions).Commands));
        Assert.NotEqual(item.Id, placeholder.Id);
    }

    [Fact]
    public void SVC_005_a_filled_copy_becomes_its_placeholder()
    {
        var item = new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = Catalog(5), OriginShowId = I<Show>(5), FilledFrom = OpeningSong };
        var template = ToTemplate(SampleData.Service() with { Items = [item], Actions = [] }); // even when its catalog Show is gone

        Assert.Equal(OpeningSong, Assert.IsType<PlaceholderItem>(Assert.Single(template.Items)).Placeholder);
    }

    [Fact]
    public void SVC_036_SVC_005_save_as_template_turns_it_back_into_the_Placeholder_and_leaves_nothing_out()
    {
        var sermon = new PlaceholderItem { Id = I<ServiceItem>(1), Placeholder = new PlaceholderSpec { Label = "Sermon" } };
        var item = ShowItems.FillWithNewShow(sermon, TemplateSet.Empty);

        var made = ServiceCopying.ToTemplate(SampleData.Service() with { Items = [item], Actions = [] }, "x", _ => null);

        Assert.Equal(sermon.Placeholder, Assert.IsType<PlaceholderItem>(Assert.Single(made.Template.Items)).Placeholder);
        Assert.Empty(made.LeftOut);
    }

    [Fact]
    public void SVC_005_a_show_copy_becomes_a_reference_to_its_catalog_show_with_its_skips()
    {
        var item = new ShowCopyItem
        {
            Id = I<ServiceItem>(1),
            LocalShow = Catalog(9),
            OriginShowId = I<Show>(5),
            SkippedSlideIds = [I<Slide>(50)],
            TemplateOverrideId = I<Template>(4),
        };
        var template = ToTemplate(SampleData.Service() with { Items = [item], Actions = [] }, 5);

        var reference = Assert.IsType<ShowReferenceItem>(Assert.Single(template.Items));
        Assert.Equal(I<Show>(5), reference.ShowId);
        Assert.Equal([I<Slide>(50)], reference.SkippedSlideIds.ToArray());
        Assert.Equal(item.TemplateOverrideId, reference.TemplateOverrideId);
        Assert.Null(reference.FilledFrom);
    }

    [Fact]
    public void SVC_005_a_copy_whose_show_was_deleted_is_left_out_and_reported()
    {
        var gone = new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = Catalog(9) with { Title = "Announcements" }, OriginShowId = I<Show>(5) };
        var orphan = new ShowCopyItem { Id = I<ServiceItem>(2), LocalShow = Catalog(10) with { Title = "Extra" } };
        var kept = new ShowReferenceItem { Id = I<ServiceItem>(3), ShowId = I<Show>(5) };

        var made = ServiceCopying.ToTemplate(SampleData.Service() with { Items = [gone, orphan, kept], Actions = [] }, "x", _ => null);

        Assert.Single(made.Template.Items);
        Assert.Equal(
            ["Announcements (its catalog Show was deleted)", "Extra (it has no catalog Show)"],
            made.LeftOut.Select(l => l.ToString()));
    }

    [Fact]
    public void SVC_005_SCR_021_a_scripture_item_becomes_a_stub_keeping_label_bible_template_and_settings()
    {
        var template = ToTemplate(SampleData.Service()); // the sample Service has a generated Scripture Item

        var stub = Assert.IsType<ScriptureItem>(template.Items.Single(i => i is ScriptureItem));
        Assert.Null(stub.Generated);
        Assert.False(stub.SlidesEdited);
        Assert.Equal("", stub.Scripture.Reference);
        Assert.Equal("Sermon text", stub.Scripture.Label);
        Assert.Equal("esv", stub.Scripture.BibleId);
        Assert.True(stub.Scripture.ShowReferenceLine);
        Assert.False(stub.Scripture.ShowVerseNumbers);
        Assert.Equal(I<Template>(3), stub.Scripture.TemplateId);
    }

    [Fact]
    public void SVC_005_item_ids_are_new_and_actions_follow_them()
    {
        var service = SampleData.Service(); // item 100 filled (-> placeholder), 102 a placeholder, a jump to item 102
        var template = ToTemplate(service, 5);

        Assert.Empty(service.Items.Select(i => i.Id).Intersect(template.Items.Select(i => i.Id)));
        var jump = Assert.Single(Assert.Single(template.Actions, a => a.Trigger is ServiceStarted).Commands.OfType<GoToItem>());
        Assert.Equal(template.Items.Single(i => i is PlaceholderItem { Placeholder.Label: "Communion liturgy" }).Id, jump.ItemId);
    }

    [Fact]
    public void VAR_004_save_as_keeps_every_name_and_clears_every_value()
    {
        var template = ToTemplate(SampleData.Service());

        Assert.Equal(["preacher", "sermon_title"], template.Variables.Select(v => v.Name));
        Assert.All(template.Variables, v => Assert.Equal("", v.Value));
    }

    [Fact]
    public void SVC_030_actions_are_copied_and_the_id_is_the_replaced_templates()
    {
        var service = SampleData.Service();
        var replaced = I<ServiceTemplate>(77);
        var template = ServiceCopying.ToTemplate(service, "Sunday Morning", _ => null, replaced).Template;

        Assert.Equal(replaced, template.Id);
        Assert.Equal("Sunday Morning", template.Name);
        Assert.Equal(service.Actions.Length, template.Actions.Length);
        Assert.NotEqual(replaced, ServiceCopying.ToTemplate(service, "x", _ => null).Template.Id);
    }

    [Fact]
    public void SVC_035_a_service_from_a_template_shares_nothing_with_it()
    {
        var template = SampleData.ServiceTemplate();
        var service = ServiceCopying.FromTemplate(template, "x", Date);

        _ = template with { Name = "Changed", Items = [], Variables = [new Variable { Name = "other" }] };

        Assert.Equal(template.Items.Length, service.Items.Length);
        Assert.Equal("preacher", Assert.Single(service.Variables).Name);
        Assert.Equal(template.Id, service.CreatedFromServiceTemplateId);
    }

    [Fact]
    public void VAR_004_a_new_service_copies_the_templates_names_and_any_defaults_in_the_file()
    {
        var template = SampleData.ServiceTemplate() with
        {
            Variables = [new Variable { Name = "preacher", Value = "TBD" }, new Variable { Name = "sermonTitle" }],
        };
        var service = ServiceCopying.FromTemplate(template, "x", Date);

        Assert.Equal(["TBD", ""], service.Variables.Select(v => v.Value));
        Assert.Equal(["preacher", "sermonTitle"], service.Variables.Select(v => v.Name));
    }
}
