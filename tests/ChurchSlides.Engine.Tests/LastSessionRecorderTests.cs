using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>SAFE-005: while presenting, the slide on the Output goes into last-session.json with throttled writes (C9.1 decision 2).</summary>
public class LastSessionRecorderTests
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    }

    private sealed class FakeStore : ILastSessionStore
    {
        public List<LastSession> Saved { get; } = [];
        public bool Fail { get; set; }
        public bool Throw { get; set; }

        public LastSession Load() => Saved.LastOrDefault() ?? new();

        public SaveResult Save(LastSession session)
        {
            if (Throw) throw new IOException("disk gone");
            if (Fail) return new(SaveOutcome.IoFailed, Error: "denied");
            Saved.Add(session);
            return new(SaveOutcome.Saved);
        }
    }

    private static readonly Show Song = Show(10, 1, 2, 3, 4);

    private static PresentationSession Session(IClock clock) =>
        new(Service(1, Day, Ref(100, 10)), id => id == Song.Id ? Song : null, () => [], e => throw e, clock);

    private static LastSession At(int slide) => new()
    {
        Running = true,
        ServiceId = I<Service>(1),
        ItemId = I<ServiceItem>(100),
        SlideId = I<Slide>(slide),
        Presenting = true,
    };

    [Fact]
    public void SAFE_005_recorder_writes_on_start_and_stop_at_once()
    {
        var clock = new FakeClock();
        var store = new FakeStore();
        var session = Session(clock);
        using var recorder = new LastSessionRecorder(session, store, clock, _ => { });

        session.StartPresenting(ServiceMode.Live, Operator);
        Assert.Equal([At(1)], store.Saved);

        session.Next(Operator); // within 2 s: waits for a tick
        session.StopPresenting(Operator);

        Assert.Equal([At(1), new LastSession { Running = true, ServiceId = I<Service>(1) }], store.Saved);
        recorder.Tick();
        Assert.Equal(2, store.Saved.Count); // the pending move was overtaken by the stop
    }

    [Fact]
    public void SAFE_005_moves_within_2_s_are_written_on_the_next_tick()
    {
        var clock = new FakeClock();
        var store = new FakeStore();
        var session = Session(clock);
        using var recorder = new LastSessionRecorder(session, store, clock, _ => { });
        session.StartPresenting(ServiceMode.Rehearse, Operator);

        clock.Now = clock.Now.AddSeconds(1);
        session.Next(Operator);
        session.Next(Operator);
        Assert.Single(store.Saved);

        recorder.Tick();
        Assert.Equal([At(1), At(3)], store.Saved);
        recorder.Tick();
        Assert.Equal(2, store.Saved.Count); // nothing new

        clock.Now = clock.Now.AddSeconds(2);
        session.Next(Operator); // 2 s since the last write: at once
        Assert.Equal([At(1), At(3), At(4)], store.Saved);
    }

    [Fact]
    public void SAFE_005_a_failed_write_is_logged_and_presenting_goes_on()
    {
        var clock = new FakeClock();
        var store = new FakeStore { Fail = true };
        var log = new List<string>();
        var session = Session(clock);
        using var recorder = new LastSessionRecorder(session, store, clock, log.Add);

        session.StartPresenting(ServiceMode.Live, Operator);
        store.Fail = false;
        store.Throw = true;
        clock.Now = clock.Now.AddSeconds(5);
        session.Next(Operator);

        Assert.True(session.State.IsPresenting);
        Assert.Equal(I<Slide>(2), session.State.Current?.SlideId);
        Assert.Equal(2, log.Count);
        Assert.All(log, line => Assert.StartsWith("Last session", line));
    }

    [Fact]
    public void SAFE_005_recorder_uses_IClock()
    {
        var clock = new FakeClock();
        var store = new FakeStore();
        var session = Session(clock);
        using var recorder = new LastSessionRecorder(session, store, clock, _ => { });
        session.StartPresenting(ServiceMode.Live, Operator);

        clock.Now = clock.Now.AddSeconds(1.9);
        session.Next(Operator);
        Assert.Single(store.Saved); // real time doesn't count, only the clock

        clock.Now = clock.Now.AddSeconds(0.1);
        session.Next(Operator);
        Assert.Equal([At(1), At(3)], store.Saved);
    }

    [Fact]
    public void SAFE_005_nothing_is_written_while_not_presenting_or_after_dispose()
    {
        var clock = new FakeClock();
        var store = new FakeStore();
        var session = Session(clock);
        var recorder = new LastSessionRecorder(session, store, clock, _ => { });

        session.Select(I<ServiceItem>(100), I<Slide>(2), Operator);
        recorder.Tick();
        Assert.Empty(store.Saved);

        recorder.Dispose();
        session.StartPresenting(ServiceMode.Live, Operator);
        Assert.Empty(store.Saved);
    }
}
