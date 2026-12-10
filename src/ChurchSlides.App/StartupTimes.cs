using System.Globalization;

namespace ChurchSlides.App;

public enum StartupPhase
{
    Settings,
    Library,
    MainWindow,
    Output,
}

/// <summary>
/// The startup line (C9.2 decision 2, PLT-002): each phase's time from process start, written once when every phase
/// has been marked. Later marks are ignored. Use on one thread.
/// </summary>
/// <param name="methodsCompiled">Methods compiled at run time so far, read when the line is written (C9.3 decision 1):
/// shows whether the precompiled code was used.</param>
public sealed class StartupTimes(Func<TimeSpan> sinceStart, Func<long> methodsCompiled, Action<string> write)
{
    private readonly Dictionary<StartupPhase, TimeSpan> marks = [];
    private bool written;

    public void Mark(StartupPhase phase)
    {
        if (written || !marks.TryAdd(phase, sinceStart()) || marks.Count < Enum.GetValues<StartupPhase>().Length)
            return;
        written = true;
        var c = CultureInfo.InvariantCulture;
        write(string.Create(c, $"Startup {marks.Values.Max().TotalSeconds:F1} s, {methodsCompiled():N0} methods compiled: settings {marks[StartupPhase.Settings].TotalSeconds:F1} s, Library {marks[StartupPhase.Library].TotalSeconds:F1} s, Home {marks[StartupPhase.MainWindow].TotalSeconds:F1} s, Output {marks[StartupPhase.Output].TotalSeconds:F1} s."));
    }
}
