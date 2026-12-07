namespace ChurchSlides.App.Tests;

/// <summary>The startup line (C9.2 decision 2), from process start.</summary>
public sealed class StartupTimesTests
{
    [Fact]
    public void PLT_002_startup_line_names_each_phase_from_process_start()
    {
        var now = TimeSpan.Zero;
        var lines = new List<string>();
        var times = new StartupTimes(() => now, lines.Add);

        now = TimeSpan.FromSeconds(0.12);
        times.Mark(StartupPhase.Settings);
        now = TimeSpan.FromSeconds(0.61);
        times.Mark(StartupPhase.Library);
        now = TimeSpan.FromSeconds(2.38);
        times.Mark(StartupPhase.Output); // the Output may render before the main window
        Assert.Empty(lines);
        now = TimeSpan.FromSeconds(2.44);
        times.Mark(StartupPhase.MainWindow);
        now = TimeSpan.FromSeconds(9);
        times.Mark(StartupPhase.MainWindow); // a second render is not startup

        Assert.Equal(["Startup 2.4 s: settings 0.1 s, Library 0.6 s, Home 2.4 s, Output 2.4 s."], lines);
    }
}
