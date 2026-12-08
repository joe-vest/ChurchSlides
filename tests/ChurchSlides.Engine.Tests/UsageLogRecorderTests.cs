using ChurchSlides.Domain;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Time;
using ChurchSlides.Storage;
using static ChurchSlides.Engine.CommandOrigin;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>The CCLI usage log follows a Service while it is presented in Live (CCLI-010, MODE-003, DEC-011).</summary>
public sealed class UsageLogRecorderTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 12, 6);

    private readonly TestLibrary lib = new();
    private readonly FakeClock clock = new();
    private readonly List<string> log = [];
    private readonly Dictionary<Id<Show>, Show> shows = new()
    {
        [I<Show>(100)] = Song(100, "111", 10, 11),
        [I<Show>(101)] = Song(101, "222", 12),
        [I<Show>(102)] = Song(102, null, 13) with { Metadata = new SongMetadata { Authors = "Isaac Watts", IsPublicDomain = true } },
    };

    public void Dispose() => lib.Dispose();

    private static Show Song(int id, string? ccli, params int[] slides) =>
        Show(id, slides) with { Title = $"Song {id}", Metadata = new SongMetadata { Authors = "Writer", Copyright = "2020", CcliSongNumber = ccli } };

    private IUsageLogRepository Logs => lib.Library.UsageLogs;

    private string[] LogFiles() =>
        Directory.Exists(lib.Library.Layout.UsageLogFolder) ? Directory.GetFiles(lib.Library.Layout.UsageLogFolder) : [];

    private (PresentationSession Session, UsageLogRecorder Recorder) Start(IUsageLogRepository? logs = null)
    {
        var service = Service(1, Day, Ref(1, 100), Ref(2, 102), Ref(3, 101));
        var session = new PresentationSession(service, id => shows.GetValueOrDefault(id), () => [], e => throw e, clock);
        return (session, new UsageLogRecorder(session, logs ?? Logs, id => shows.GetValueOrDefault(id), clock, log.Add));
    }

    /// <summary>The reportable entries' numbers; the public domain hymn is logged too, not reportable (CCLI-011).</summary>
    private string[] Numbers() => [.. Logs.Load(I<Service>(1))!.Entries.Where(e => e.Reportable).Select(e => e.CcliSongNumber!)];

    [Fact]
    public void MODE_003_rehearsing_writes_nothing()
    {
        var (session, recorder) = Start();
        using var _ = recorder;

        session.StartPresenting(ServiceMode.Rehearse, Operator);
        session.Next(Operator);
        session.StopPresenting(Operator);

        Assert.Empty(LogFiles());
    }

    [Fact]
    public void CCLI_010_go_live_writes_the_log()
    {
        var (session, recorder) = Start();
        using var _ = recorder;

        session.StartPresenting(ServiceMode.Live, Operator);

        Assert.Equal(["111", "222"], Numbers());
        Assert.Equal(clock.Now, Logs.Load(I<Service>(1))!.LoggedAt);
        Assert.Empty(log);
    }

    [Fact]
    public void CCLI_010_MODE_002_switching_to_Live_writes_the_log()
    {
        var (session, recorder) = Start();
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Rehearse, Operator);

        session.SetMode(ServiceMode.Live, Operator);

        Assert.Equal(["111", "222"], Numbers());
    }

    [Fact]
    public void CCLI_010_slide_changes_do_not_rewrite()
    {
        var counting = new CountingLogs(Logs);
        var (session, recorder) = Start(counting);
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Live, Operator);

        session.Next(Operator);
        session.NextItem(Operator);
        session.ToggleScreen(ScreenState.Black, Operator);

        Assert.Equal(1, counting.Saves);
    }

    [Fact]
    public void CCLI_010_a_swapped_song_while_Live_rewrites()
    {
        var (session, recorder) = Start();
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Live, Operator);
        shows[I<Show>(103)] = Song(103, "333", 14);
        clock.Now += TimeSpan.FromMinutes(5);

        session.Refresh(session.State.Service with { Items = [Ref(1, 100), Ref(2, 102), Ref(3, 103)] });

        Assert.Equal(["111", "333"], Numbers());
        Assert.Equal(clock.Now, Logs.Load(I<Service>(1))!.LoggedAt);
    }

    [Fact]
    public void CCLI_010_a_show_metadata_edit_while_Live_rewrites()
    {
        var (session, recorder) = Start();
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Live, Operator);

        shows[I<Show>(101)] = Song(101, "999", 12);
        session.Refresh(session.State.Service);

        Assert.Equal(["111", "999"], Numbers());
    }

    [Fact]
    public void CCLI_010_a_swap_after_Live_ended_does_not_rewrite()
    {
        var (session, recorder) = Start();
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Live, Operator);
        session.StopPresenting(Operator);

        session.Refresh(session.State.Service with { Items = [Ref(1, 100)] });
        session.StartPresenting(ServiceMode.Rehearse, Operator);

        Assert.Equal(["111", "222"], Numbers());
    }

    [Fact]
    public void CCLI_010_going_Live_again_does_not_rewrite_an_unchanged_log_but_restores_a_deleted_one()
    {
        var counting = new CountingLogs(Logs);
        var (session, recorder) = Start(counting);
        using var _ = recorder;
        session.StartPresenting(ServiceMode.Live, Operator);
        session.StopPresenting(Operator);

        session.StartPresenting(ServiceMode.Live, Operator);
        Assert.Equal(1, counting.Saves);

        session.StopPresenting(Operator);
        File.Delete(Assert.Single(LogFiles()));
        session.StartPresenting(ServiceMode.Live, Operator);
        Assert.Equal(2, counting.Saves);
        Assert.Single(LogFiles());
    }

    [Fact]
    public void CCLI_010_saved_is_raised_after_a_write_and_not_when_unchanged()
    {
        var (session, recorder) = Start();
        using var _ = recorder;
        var saved = new List<ServiceUsageLog>();
        recorder.Saved += saved.Add;

        session.StartPresenting(ServiceMode.Live, Operator);
        session.Next(Operator);
        session.StopPresenting(Operator);
        session.StartPresenting(ServiceMode.Live, Operator);

        Assert.True(UsageLogRules.SameContent(Logs.Load(I<Service>(1))!, Assert.Single(saved)));
        Assert.Equal(3, saved[0].Entries.Length); // the hymn too
    }

    [Fact]
    public void CCLI_010_saved_is_not_raised_when_the_save_fails()
    {
        var (session, recorder) = Start(new FailingLogs());
        using var _ = recorder;
        var saved = 0;
        recorder.Saved += _ => saved++;

        session.StartPresenting(ServiceMode.Live, Operator);

        Assert.Equal(0, saved);
    }

    [Fact]
    public void SAFE_006_CCLI_010_a_failed_save_is_logged_and_presenting_goes_on()
    {
        var (session, recorder) = Start(new FailingLogs());
        using var _ = recorder;

        session.StartPresenting(ServiceMode.Live, Operator);
        session.Next(Operator);
        session.Refresh(session.State.Service with { Items = [Ref(1, 101)] });

        Assert.True(session.State.IsPresenting);
        Assert.Equal(2, log.Count); // the IoFailed result, then the exception; the slide change didn't retry
        Assert.All(log, l => Assert.StartsWith("CCLI log for Service 1", l, StringComparison.Ordinal));
    }

    [Fact]
    public void AS_07_rehearse_then_switch_to_Live_mid_service_then_go_Live_again_and_export()
    {
        var loaded = LoadedLibrary.Load(lib.With(Template(), shows[I<Show>(100)], shows[I<Show>(101)], shows[I<Show>(102)],
            Service(1, Day, Ref(1, 100), Ref(2, 102), Ref(3, 101)),
            Service(2, Day.AddDays(-7), Ref(1, 100))).Library);
        PresentationSession Open(int id) =>
            new(loaded.FindService(I<Service>(id))!, loaded.FindShow, () => [], e => throw e, clock);

        // At home: rehearse the full Service. No log.
        var home = Open(1);
        using (new UsageLogRecorder(home, Logs, loaded.FindShow, clock, log.Add))
        {
            home.StartPresenting(ServiceMode.Rehearse, Operator);
            while (home.State.NextSlide is not null) home.Next(Operator);
            home.StopPresenting(Operator);
        }

        Assert.Empty(LogFiles());

        // At church: start in Rehearse, switch to Live mid-service. One file; the two CCLI songs reportable, the hymn not.
        var church = Open(1);
        using (new UsageLogRecorder(church, Logs, loaded.FindShow, clock, log.Add))
        {
            church.StartPresenting(ServiceMode.Rehearse, Operator);
            church.Next(Operator);
            church.SetMode(ServiceMode.Live, Operator);
            church.NextItem(Operator);
            Assert.Equal(["111", "222"], Numbers());
            Assert.Single(LogFiles());

            // End Live and Go Live again: still one file, same entries.
            church.StopPresenting(Operator);
            church.StartPresenting(ServiceMode.Live, Operator);
            church.StopPresenting(Operator);
        }

        Assert.Equal(["111", "222"], Numbers());
        Assert.Single(LogFiles());

        // A second Service in the range, then the CSV for the year.
        var lastWeek = Open(2);
        using (new UsageLogRecorder(lastWeek, Logs, loaded.FindShow, clock, log.Add))
            lastWeek.StartPresenting(ServiceMode.Live, Operator);

        var csv = UsageCsv.Write(Logs.LoadAll().Logs, new DateOnly(2026, 1, 1), Day);
        Assert.Equal("CCLI Song Number,Title,Authors,Uses\r\n111,Song 100,Writer,2\r\n222,Song 101,Writer,1\r\n", csv);
        Assert.Empty(log);
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 6, 10, 30, 0, TimeSpan.FromHours(1));
    }

    private sealed class CountingLogs(IUsageLogRepository inner) : IUsageLogRepository
    {
        public int Saves { get; private set; }

        public ServiceUsageLog? Load(Id<Service> serviceId) => inner.Load(serviceId);

        public UsageLogLoad LoadAll() => inner.LoadAll();

        public SaveResult Save(ServiceUsageLog log)
        {
            Saves++;
            return inner.Save(log);
        }
    }

    /// <summary>The first save reports a failure, the second throws.</summary>
    private sealed class FailingLogs : IUsageLogRepository
    {
        private int _saves;

        public ServiceUsageLog? Load(Id<Service> serviceId) => null;

        public UsageLogLoad LoadAll() => new([], []);

        public SaveResult Save(ServiceUsageLog log) =>
            ++_saves == 1 ? new(SaveOutcome.IoFailed, Error: "disk full") : throw new IOException("gone");
    }
}
