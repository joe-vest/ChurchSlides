using System.Diagnostics;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;

namespace ChurchSlides.Projectors.Tests;

/// <summary>The link's own thread (PRJ-005, C11.5 decision 2): no caller ever waits for a port. Real time, so few.</summary>
public sealed class ProjectorThreadTests
{
    private static void Until(Func<bool> done) => Assert.True(SpinWait.SpinUntil(done, TimeSpan.FromSeconds(20)));

    [Fact]
    public void PRJ_005_a_port_whose_opening_blocks_holds_up_neither_the_other_projector_nor_closing()
    {
        using var stuck = new ManualResetEventSlim();
        var opening = new ManualResetEventSlim();
        var blocked = ProjectorLink.Start("COM7", () => new StuckLine(opening, stuck), new SystemClock(), _ => { });
        using var other = ProjectorLink.Start("COM8", () => new FakeProjector(new FakeClock()) { Power = true }, new SystemClock(), _ => { });
        Assert.True(opening.Wait(TimeSpan.FromSeconds(20)));

        blocked.SetBlank(true);
        Until(() => other.Status.State == ProjectorState.On);
        var watch = Stopwatch.StartNew();
        blocked.Dispose();

        Assert.InRange(watch.Elapsed.TotalSeconds, 1, 10); // 2 s, with room for a busy computer
        stuck.Set();
    }

    [Fact]
    public void PRJ_005_a_wish_wakes_the_link_and_closing_ends_a_test_and_closes_the_port()
    {
        var projector = new FakeProjector(new FakeClock()) { Power = true };
        var link = ProjectorLink.Start("COM7", () => projector, new SystemClock(), _ => { });
        Until(() => link.Status.State == ProjectorState.On);

        link.Test();
        Until(() => link.Status.State == ProjectorState.Blank);
        link.Dispose();

        Assert.False(projector.Blank);
        Assert.False(projector.IsOpen);
    }

    private sealed class StuckLine(ManualResetEventSlim opening, ManualResetEventSlim release) : ISerialLine
    {
        public void Open()
        {
            opening.Set();
            release.Wait();
        }

        public void Send(string frame) { }

        public string Read(TimeSpan wait) => "";

        public void Dispose() { }
    }
}
