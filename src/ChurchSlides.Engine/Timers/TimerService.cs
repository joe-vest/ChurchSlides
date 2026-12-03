using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.Engine.Timers;

/// <summary>
/// The Library's Timers while presenting (ARCH 6.4), for <see cref="PresentationSession"/>, which calls it inside its
/// command queue. Every end time sits on a whole second of the clock (C5.1 decision 1), so values change together on
/// the system's second and never drift (TMR-011). Nothing here is saved (TMR-017).
/// </summary>
internal sealed class TimerService
{
    private readonly IClock _clock;
    private readonly Dictionary<string, Runtime> _started = new(VariableNames.Comparer); // a Timer not here is Stopped
    private IReadOnlyList<CountdownTimer> _timers = [];

    private sealed record Runtime(TimerState State, DateTimeOffset StartedAt, DateTimeOffset EndsAt);

    public TimerService(IClock clock, IEnumerable<CountdownTimer> timers)
    {
        _clock = clock;
        Reconcile(timers);
    }

    /// <summary>
    /// Takes the Library's definitions (C5.1 decision 8, C5.1c decision 8). A Running Timer keeps its start and recomputes its end, an
    /// Expired one stays as it is, a removed one is dropped and a new one is Stopped.
    /// </summary>
    public void Reconcile(IEnumerable<CountdownTimer> timers)
    {
        _timers = [.. timers.DistinctBy(t => t.Name, VariableNames.Comparer)];
        foreach (var (name, runtime) in _started.ToArray())
        {
            if (Find(name) is not { } timer) _started.Remove(name);
            else if (runtime.State == TimerState.Running) _started[name] = runtime with { EndsAt = EndOf(timer, runtime.StartedAt) };
        }
    }

    /// <summary>
    /// Starts a Stopped or restarts an Expired Timer; a Running one carries on (TMR-012). A clock Timer whose target has
    /// passed goes straight to Expired, and <see cref="Tick"/> never reports it (TMR-008). Unknown names do nothing.
    /// </summary>
    public void Start(string name)
    {
        if (Find(name) is not { } timer) return;
        if (_started.TryGetValue(name, out var runtime) && runtime.State == TimerState.Running) return;

        var now = _clock.Now;
        var start = WholeSecond(now);
        var end = EndOf(timer, start);
        var isLate = timer.Type == TimerType.CountdownToClockTime && end <= now;
        _started[timer.Name] = new(isLate ? TimerState.Expired : TimerState.Running, start, end);
    }

    /// <summary>Starts a Stopped Timer that starts when displayed (TMR-013). An Expired one isn't restarted.</summary>
    public void Display(string name)
    {
        if (Find(name) is { AutoStartOnDisplay: true } && !_started.ContainsKey(name)) Start(name);
    }

    public void Stop(string name) => _started.Remove(name);

    public void Reset() => _started.Clear();

    /// <summary>Expires the Running Timers that have reached zero and returns their names, once per start (TMR-007).</summary>
    public IReadOnlyList<string> Tick()
    {
        var now = _clock.Now;
        var expired = new List<string>();
        foreach (var timer in _timers)
        {
            if (!_started.TryGetValue(timer.Name, out var runtime) || runtime.State != TimerState.Running || now < runtime.EndsAt)
                continue;

            _started[timer.Name] = runtime with { State = TimerState.Expired };
            expired.Add(timer.Name);
        }

        return expired;
    }

    public TimerValues Values()
    {
        var now = _clock.Now;
        return new(_timers.Select(t => KeyValuePair.Create(t.Name, DisplayOf(t, now))));
    }

    private TimerDisplay DisplayOf(CountdownTimer timer, DateTimeOffset now)
    {
        var runtime = _started.GetValueOrDefault(timer.Name);

        // Stopped: the full duration, or the live time to today's target (TMR-014).
        var remaining = runtime is not null ? runtime.EndsAt - now
            : timer.Type == TimerType.CountdownDuration ? timer.Duration ?? TimeSpan.Zero
            : EndOf(timer, now) - now;

        var seconds = (int)Math.Ceiling(remaining.TotalSeconds); // rounded up: 4:59.2 left shows 5:00
        if (timer.EndBehavior == TimerEndBehavior.HoldAtZero) seconds = Math.Max(0, seconds);

        return new(
            TimerFormat.Format(seconds),
            timer.WarningColorHex is not null && seconds <= timer.WarningThresholdSeconds,
            runtime?.State ?? TimerState.Stopped);
    }

    private CountdownTimer? Find(string name) => _timers.FirstOrDefault(t => VariableNames.Comparer.Equals(t.Name, name));

    /// <summary>A duration after the start, or the target time on the start's day, seconds dropped.</summary>
    private static DateTimeOffset EndOf(CountdownTimer timer, DateTimeOffset start)
    {
        if (timer.Type == TimerType.CountdownDuration)
            return start + TimeSpan.FromSeconds(Math.Floor((timer.Duration ?? TimeSpan.Zero).TotalSeconds));

        var target = timer.TargetClockTime ?? TimeOnly.MinValue;
        return new DateTimeOffset(start.Year, start.Month, start.Day, target.Hour, target.Minute, 0, start.Offset);
    }

    private static DateTimeOffset WholeSecond(DateTimeOffset time) => time.AddTicks(-(time.Ticks % TimeSpan.TicksPerSecond));
}
