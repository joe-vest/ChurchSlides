using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>The Mode goes into the Service state file when presenting starts (MODE-005) or switches (MODE-002, ARCH 6.6).</summary>
public class ServiceStateRecorderTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private static PresentationSession Session() =>
        new(Service(1, Day, Ref(100, 10)), id => null, () => [], e => throw e, new SystemClock());

    [Theory]
    [InlineData(ServiceMode.Live)]
    [InlineData(ServiceMode.Rehearse)]
    public void MODE_005_starting_to_present_writes_the_mode_and_keeps_the_dismissals(ServiceMode mode)
    {
        using var lib = new TestLibrary();
        var states = lib.Library.ServiceStates;
        var dismissal = new CheckDismissal { Rule = "empty-variable", Target = "preacher" };
        var other = mode == ServiceMode.Live ? ServiceMode.Rehearse : ServiceMode.Live;
        states.Save(ServiceState.Defaults(I<Service>(1)) with { Mode = other, Dismissals = [dismissal], LogPromptDeclined = true });
        var session = Session();
        using var recorder = new ServiceStateRecorder(session, states, _ => { });

        session.StartPresenting(mode, Operator);

        var saved = states.Load(I<Service>(1)).State;
        Assert.Equal(mode, saved.Mode);
        Assert.Equal(dismissal, Assert.Single(saved.Dismissals));
        Assert.True(saved.LogPromptDeclined);
    }

    [Fact]
    public void MODE_005_only_the_start_of_presenting_writes()
    {
        using var lib = new TestLibrary();
        var states = new CountingStates(lib.Library.ServiceStates);
        var session = Session();
        using var recorder = new ServiceStateRecorder(session, states, _ => { });

        session.StartPresenting(ServiceMode.Live, Operator);
        session.ToggleScreen(ScreenState.Black, Operator);
        session.StopPresenting(Operator);
        session.StartPresenting(ServiceMode.Rehearse, Operator);

        Assert.Equal(2, states.Saves);
        Assert.Equal(ServiceMode.Rehearse, states.Load(I<Service>(1)).State.Mode);
    }

    [Fact]
    public void MODE_002_switching_to_Live_while_presenting_is_saved()
    {
        using var lib = new TestLibrary();
        var states = new CountingStates(lib.Library.ServiceStates);
        var session = Session();
        using var recorder = new ServiceStateRecorder(session, states, _ => { });
        session.StartPresenting(ServiceMode.Rehearse, Operator);

        session.SetMode(ServiceMode.Live, Operator);
        session.Next(Operator);

        Assert.Equal(2, states.Saves);
        Assert.Equal(ServiceMode.Live, states.Load(I<Service>(1)).State.Mode);
    }

    [Fact]
    public void SAFE_006_a_failed_save_is_logged_and_presenting_goes_on()
    {
        var log = new List<string>();
        var session = Session();
        using var recorder = new ServiceStateRecorder(session, new FailingStates(), log.Add);

        session.StartPresenting(ServiceMode.Live, Operator);
        session.StopPresenting(Operator);
        session.StartPresenting(ServiceMode.Live, Operator);

        Assert.True(session.State.IsPresenting);
        Assert.Equal(2, log.Count); // the IoFailed result, then the exception
        Assert.All(log, l => Assert.Contains("Service state", l, StringComparison.Ordinal));
    }

    private sealed class CountingStates(IServiceStateRepository inner) : IServiceStateRepository
    {
        public int Saves { get; private set; }

        public ServiceStateLoad Load(Id<Service> serviceId) => inner.Load(serviceId);

        public SaveResult Save(ServiceState state)
        {
            Saves++;
            return inner.Save(state);
        }

        public SaveResult Delete(Id<Service> serviceId) => inner.Delete(serviceId);
    }

    /// <summary>The first save reports a failure, the second throws.</summary>
    private sealed class FailingStates : IServiceStateRepository
    {
        private int _saves;

        public ServiceStateLoad Load(Id<Service> serviceId) => new(ServiceState.Defaults(serviceId), LoadStatus.Ok, null);

        public SaveResult Save(ServiceState state) =>
            ++_saves == 1 ? new(SaveOutcome.IoFailed, Error: "disk full") : throw new IOException("gone");

        public SaveResult Delete(Id<Service> serviceId) => new(SaveOutcome.Unchanged);
    }
}
