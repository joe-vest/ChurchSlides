using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Engine.Check;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

public class ServiceCheckTests
{
    private static readonly Id<Service> ServiceId = I<Service>(1);

    /// <summary>Two placeholders and a Song with no CCLI number: three warnings.</summary>
    private static CheckInput Broken(Show? song = null) => Input(
        Service(1, Day, Placeholder(100, "Opening"), Placeholder(101, "Closing"), Ref(102, 10)),
        song ?? Show(10, 1));

    private static PlaceholderItem Placeholder(int id, string label) =>
        new() { Id = I<ServiceItem>(id), Placeholder = new PlaceholderSpec { Label = label } };

    [Fact]
    public void CHK_002_dismissed_warnings_are_hidden_and_the_others_kept()
    {
        using var lib = new TestLibrary();
        var dismissals = new CheckDismissals(lib.Library.ServiceStates, _ => { });
        var warnings = ServiceCheck.Run(Broken());

        Assert.True(dismissals.Dismiss(ServiceId, warnings[1]));

        var visible = ServiceCheck.Visible(warnings, dismissals.Load(ServiceId));
        Assert.Equal([warnings[0], warnings[2]], visible);
    }

    [Fact]
    public void CHK_002_Show_again_restores_every_warning()
    {
        using var lib = new TestLibrary();
        var dismissals = new CheckDismissals(lib.Library.ServiceStates, _ => { });
        var warnings = ServiceCheck.Run(Broken());
        dismissals.Dismiss(ServiceId, warnings[0]);
        dismissals.Dismiss(ServiceId, warnings[2]);

        Assert.True(dismissals.ShowAgain(ServiceId));

        Assert.Equal(warnings, ServiceCheck.Visible(warnings, dismissals.Load(ServiceId)));
    }

    [Fact]
    public void CHK_002_a_dismissal_survives_an_unrelated_edit()
    {
        using var lib = new TestLibrary();
        var dismissals = new CheckDismissals(lib.Library.ServiceStates, _ => { });
        var ccli = ServiceCheck.Run(Broken()).Single(w => w.Rule == CheckRules.SongCcli);
        dismissals.Dismiss(ServiceId, ccli);

        var edited = Show(10, 1, 2) with { Title = "Renamed" };
        var after = ServiceCheck.Visible(ServiceCheck.Run(Broken(edited)), dismissals.Load(ServiceId));

        Assert.DoesNotContain(after, w => w.Rule == CheckRules.SongCcli);
        Assert.Equal(2, after.Count);
    }

    [Fact]
    public void CHK_002_dismissing_keeps_the_Mode_and_earlier_dismissals()
    {
        using var lib = new TestLibrary();
        var states = lib.Library.ServiceStates;
        var earlier = new CheckDismissal { Rule = "other", Target = "x" };
        states.Save(ServiceState.Defaults(ServiceId) with { Mode = ServiceMode.Live, Dismissals = [earlier] });
        var dismissals = new CheckDismissals(states, _ => { });
        var warning = ServiceCheck.Run(Broken())[0];

        dismissals.Dismiss(ServiceId, warning);
        dismissals.Dismiss(ServiceId, warning);

        var saved = states.Load(ServiceId).State;
        Assert.Equal(ServiceMode.Live, saved.Mode);
        Assert.Equal([earlier, new CheckDismissal { Rule = warning.Rule, Target = warning.Target }], saved.Dismissals.ToArray());
    }

    [Fact]
    public void CHK_002_a_failed_save_is_logged_and_does_not_throw()
    {
        var log = new List<string>();
        var dismissals = new CheckDismissals(new FailingStates(), log.Add);
        var warning = ServiceCheck.Run(Broken())[0];

        Assert.False(dismissals.Dismiss(ServiceId, warning));
        Assert.False(dismissals.Dismiss(ServiceId, warning));
        Assert.Equal(ServiceState.Defaults(ServiceId), dismissals.Load(ServiceId) with { Dismissals = [] });
        Assert.Equal(3, log.Count); // two saves and the load
    }

    [Fact]
    public void CHK_001_the_sample_Service_gives_only_its_deliberate_gaps()
    {
        using var lib = new TestLibrary();
        Assert.Empty(SampleLibrary.Write(lib.Library));
        var loaded = LoadedLibrary.Load(lib.Library);
        var service = loaded.FindService(SampleLibrary.ServiceId)!;

        // Its Scripture reading gets its slides when the app creates the sample (generating needs the App's measure).
        var sources = ScriptureSources.For(loaded, lib.Library.Layout, Path.Combine(lib.Root, "cache"), _ => []);
        service = service with
        {
            Items = [.. service.Items.Select(i => i is ScriptureItem s ? ScriptureItems.Regenerate(s, sources).Item : i)],
        };
        var input = CheckInput.For(service, loaded) with { MediaExists = path => File.Exists(path.ResolveUnder(lib.Root)) };

        // The sample keeps a Placeholder, a missing Show and a cued song without its audio file on purpose; nothing else is flagged.
        Assert.Equal(
            [CheckRules.Placeholder, CheckRules.MissingShow, CheckRules.MissingMedia],
            ServiceCheck.Run(input).Select(w => w.Rule));
    }

    [Fact]
    public void CHK_001_rules_run_in_order_and_a_rule_and_target_appear_once()
    {
        var warnings = ServiceCheck.Run(Broken() with { OutputFullScreen = false });

        Assert.Equal([CheckRules.Placeholder, CheckRules.Placeholder, CheckRules.SongCcli, CheckRules.OutputDisplay], warnings.Select(w => w.Rule));
        Assert.Equal(warnings.Count, warnings.DistinctBy(w => (w.Rule, w.Target)).Count());
    }

    /// <summary>Saves report a failure, then throw; loads throw after the first.</summary>
    private sealed class FailingStates : IServiceStateRepository
    {
        private int _saves;
        private int _loads;

        public ServiceStateLoad Load(Id<Service> serviceId) =>
            ++_loads <= 2 ? new(ServiceState.Defaults(serviceId), LoadStatus.Ok, null) : throw new IOException("gone");

        public SaveResult Save(ServiceState state) =>
            ++_saves == 1 ? new(SaveOutcome.IoFailed, Error: "disk full") : throw new IOException("gone");

        public SaveResult Delete(Id<Service> serviceId) => new(SaveOutcome.Unchanged);
    }
}
