using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;

namespace ChurchSlides.Projectors;

/// <summary>
/// One projector on its COM port, worked by a thread of its own (PRJ-005, C11.5 decision 2): opening an absent Bluetooth
/// port can block for many seconds and can't be canceled. It works towards what is wanted, not through a queue (decision 3),
/// asks for the state now and then (decision 6), and reconnects by itself. <see cref="Step"/> does the next piece of work
/// and says how long to wait, so tests run it on a fake clock without the thread.
/// </summary>
public sealed class ProjectorLink : IProjector
{
    private static readonly TimeSpan TestBlank = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(2);
    private static readonly int[] ReopenSeconds = [5, 10, 30];

    private readonly string port;
    private readonly Func<ISerialLine> connect;
    private readonly IClock clock;
    private readonly Action<string> log;

    // Shared with the callers, under the lock.
    private readonly Lock gate = new();
    private readonly AutoResetEvent wake = new(false);
    private bool? wantedPower;
    private bool? wantedBlank;
    private bool testAsked;
    private bool isTesting;
    private DateTimeOffset? testEnds;
    private Failure? failure;
    private int powerTries;
    private int blankTries;
    private volatile bool isStopping;
    private volatile ProjectorStatus status = ProjectorStatus.Connecting;

    // The link's thread only.
    private Thread? thread;
    private ISerialLine? line;
    private bool? isOn;
    private bool isBlank;
    private (bool On, DateTimeOffset Since)? change;
    private string? lineProblem;
    private DateTimeOffset nextOpen;
    private DateTimeOffset quietUntil;
    private DateTimeOffset nextAsk;
    private int failedOpens;
    private int silences;

    internal ProjectorLink(string port, Func<ISerialLine> connect, IClock clock, Action<string> log)
    {
        this.port = port;
        this.connect = connect;
        this.clock = clock;
        this.log = log;
    }

    /// <summary>A command the projector didn't carry out: shown until it does, or until the next command.</summary>
    private sealed record Failure(bool IsPower, bool Wanted, string Text);

    public ProjectorStatus Status => status;

    public bool IsBlankChanging
    {
        get
        {
            lock (gate)
            {
                return isTesting || wantedBlank is not null;
            }
        }
    }

    public event Action? StatusChanged;

    /// <summary>Connects to the InFocus projector on <paramref name="port"/>, in the background.</summary>
    public static ProjectorLink Start(string port, IClock clock, Action<string> log) => Start(port, () => new SerialLine(port), clock, log);

    internal static ProjectorLink Start(string port, Func<ISerialLine> connect, IClock clock, Action<string> log)
    {
        var link = new ProjectorLink(port, connect, clock, log);
        link.thread = new Thread(link.Run) { IsBackground = true, Name = $"Projector {port}", Priority = ThreadPriority.BelowNormal };
        link.thread.Start();
        return link;
    }

    public void SetPower(bool on)
    {
        lock (gate)
        {
            (wantedPower, powerTries, failure) = (on, 0, null);
        }
        wake.Set();
    }

    public void SetBlank(bool blank)
    {
        lock (gate)
        {
            (wantedBlank, blankTries, failure) = (blank, 0, null);
            EndTest();
        }
        wake.Set();
    }

    public void Test()
    {
        lock (gate)
        {
            testAsked = true;
        }
        wake.Set();
    }

    /// <summary>Ends a Test's blank, closes the port and waits 2 s at most: a port stuck in opening is left to the end of the process.</summary>
    public void Dispose()
    {
        isStopping = true;
        wake.Set();
        thread?.Join(CloseWait);
    }

    private void Run()
    {
        while (!isStopping)
        {
            var wait = Step();
            if (wait > TimeSpan.Zero)
                wake.WaitOne(wait);
        }
        Close();
    }

    /// <summary>Does the next piece of work. Returns how long nothing needs doing unless a caller wants something; zero: go on.</summary>
    internal TimeSpan Step()
    {
        try
        {
            return Work();
        }
        catch (Exception e) // whatever a port throws, this thread must not take the app down (SAFE-006)
        {
            return Lose(e switch
            {
                UnauthorizedAccessException => $"{port} is in use by another program",
                FileNotFoundException => $"This computer has no {port}. Is the adapter connected?",
                _ => $"{port} doesn't connect. Is the projector's adapter on?",
            });
        }
    }

    private TimeSpan Work()
    {
        bool? power, blank;
        bool test;
        lock (gate)
        {
            if (testEnds <= clock.Now)
            {
                EndTest();
                (wantedBlank, blankTries) = (false, 0);
            }
            (power, blank, test) = (wantedPower, wantedBlank, testAsked);
        }

        // No wait is ever longer than its own length, or a clock Windows sets back would stop everything until it caught up.
        nextOpen = Within(nextOpen, TimeSpan.FromSeconds(ReopenSeconds[^1]));
        quietUntil = Within(quietUntil, InFocusProtocol.PowerQuiet);
        nextAsk = Within(nextAsk, InFocusProtocol.AskAgain);

        if (line is null)
        {
            if (clock.Now < nextOpen && !test)
                return nextOpen - clock.Now;
            line = connect();
            line.Open();
        }
        if (clock.Now < quietUntil)
            return quietUntil - clock.Now;
        if (change is null && isOn is { } on)
        {
            if (power is { } p && p != on)
                return SendPower(p);
            if (on && blank is { } b && b != isBlank)
                return SendBlank(b);
            if (power is null && blank is null && !test && clock.Now < nextAsk)
                return (testEnds < nextAsk ? testEnds.Value : nextAsk) - clock.Now;
        }
        return Ask();
    }

    private DateTimeOffset Within(DateTimeOffset time, TimeSpan longest) => clock.Now + longest is var latest && time > latest ? latest : time;

    private TimeSpan SendPower(bool on)
    {
        var refused = Command(InFocusProtocol.Power(on)) == ProjectorAnswer.Refused;
        quietUntil = clock.Now + InFocusProtocol.PowerQuiet;
        if (!refused)
            change = (on, clock.Now);
        else
            CountTry(ref powerTries, new(IsPower: true, on, $"The projector refused to turn {(on ? "on" : "off")}"));
        Show();
        return TimeSpan.Zero;
    }

    /// <summary>Sends the blank, then asks for the state at once: that is how a refusal, or silence, comes out.</summary>
    private TimeSpan SendBlank(bool blank)
    {
        if (blank)
            line!.Send(InFocusProtocol.BlankIsBlack);
        Command(InFocusProtocol.Blank(blank));
        var next = Ask();
        if (isOn == true && isBlank != blank)
        {
            CountTry(ref blankTries, new(IsPower: false, blank, blank ? "The projector didn't blank" : "The projector didn't show the picture again"));
            quietUntil = clock.Now + InFocusProtocol.Retry;
            Show();
        }
        return next;
    }

    /// <summary>A command is tried twice (C11.5, "What the old app teaches"); then the wish is given up and shown as a problem.</summary>
    private void CountTry(ref int tries, Failure failed)
    {
        lock (gate)
        {
            if (++tries < 2)
                return;
            if (failed.IsPower && wantedPower == failed.Wanted)
                (wantedPower, failure) = (null, failed);
            else if (!failed.IsPower && wantedBlank == failed.Wanted)
                (wantedBlank, failure) = (null, failed);
        }
    }

    /// <summary>Asks whether it is on and, if so, blank.</summary>
    private TimeSpan Ask()
    {
        var power = Question(InFocusProtocol.AskPower);
        if (power is ProjectorAnswer.None or ProjectorAnswer.Refused)
            return Silent();
        var on = power == ProjectorAnswer.Yes; // an echo is a projector that is off in Power Saving mode
        var blank = on ? Question(InFocusProtocol.AskBlank) : ProjectorAnswer.No;
        if (blank == ProjectorAnswer.None)
            return Silent();

        (silences, failedOpens, lineProblem) = (0, 0, null);
        (isOn, isBlank) = (on, blank == ProjectorAnswer.Yes);
        nextAsk = clock.Now + InFocusProtocol.AskAgain;
        if (change is { } c)
        {
            if (on != c.On && clock.Now - c.Since < InFocusProtocol.PowerLimit)
            {
                quietUntil = clock.Now + InFocusProtocol.Retry;
                return TimeSpan.Zero;
            }
            change = null;
            if (on != c.On)
                GiveUpPower(c.On);
        }
        Settle();
        Show();
        return TimeSpan.Zero;
    }

    private void GiveUpPower(bool on)
    {
        lock (gate)
        {
            if (wantedPower == on)
                (wantedPower, failure) = (null, new(IsPower: true, on, $"The projector didn't turn {(on ? "on" : "off")}"));
        }
    }

    /// <summary>Drops the wishes that have come true, so a later change by the projector's own remote isn't undone (decision 6).</summary>
    private void Settle()
    {
        lock (gate)
        {
            if (wantedPower == isOn)
                (wantedPower, powerTries) = (null, 0);
            if (failure is { } f && f.Wanted == (f.IsPower ? isOn : isBlank))
                failure = null;

            var test = testAsked;
            testAsked = false;
            if (isOn != true)
            {
                EndTest();
                if (wantedPower is null)
                    wantedBlank = null; // off is dark already
                return;
            }
            if (wantedBlank == isBlank)
                (wantedBlank, blankTries) = (null, 0);
            if (isTesting && isBlank)
                testEnds ??= clock.Now + TestBlank;
            else if (test && !isBlank && wantedBlank is null)
                (isTesting, wantedBlank, blankTries, failure) = (true, true, 0, null);
        }
    }

    /// <summary>No answer: normal while the power changes; otherwise asked once more, then the line is opened again.</summary>
    private TimeSpan Silent()
    {
        var isChanging = change is { } c && clock.Now - c.Since < InFocusProtocol.PowerLimit;
        if (!isChanging && ++silences >= 2)
            return Lose($"The projector doesn't answer on {port}");
        quietUntil = clock.Now + InFocusProtocol.Retry;
        return TimeSpan.Zero;
    }

    /// <summary>
    /// The port failed or the projector is silent: closed, and tried again after 5, 10, then 30 s (C11.5, "What the old app teaches").
    /// A Turn on or Turn off is dropped, since it would come as a surprise later; a blank is still wanted.
    /// </summary>
    private TimeSpan Lose(string problem)
    {
        CloseLine();
        (isOn, isBlank, change, silences, lineProblem) = (null, false, null, 0, problem);
        lock (gate)
        {
            (wantedPower, powerTries, blankTries, testAsked, failure) = (null, 0, 0, false, null);
            if (isTesting)
                wantedBlank = false;
            EndTest();
        }
        nextOpen = clock.Now + TimeSpan.FromSeconds(ReopenSeconds[Math.Min(failedOpens++, ReopenSeconds.Length - 1)]);
        Show();
        return nextOpen - clock.Now;
    }

    private void EndTest() => (isTesting, testEnds) = (false, null);

    private ProjectorAnswer Command(string frame) => Exchange(frame, InFocusProtocol.RefusalWait);

    private ProjectorAnswer Question(string frame) => Exchange(frame, InFocusProtocol.AnswerWait);

    private ProjectorAnswer Exchange(string frame, TimeSpan wait)
    {
        line!.Send(frame);
        var until = clock.Now + wait;
        var received = "";
        while (clock.Now < until)
        {
            var piece = line.Read(until - clock.Now);
            if (piece.Length == 0)
                break;
            received += piece;
            if (InFocusProtocol.Read(frame, received) is var answer and not ProjectorAnswer.None)
                return answer;
        }
        return ProjectorAnswer.None;
    }

    private void Show()
    {
        ProjectorStatus next;
        lock (gate)
        {
            next = lineProblem is not null ? new(ProjectorState.Problem, lineProblem)
                : isOn is not { } on ? ProjectorStatus.Connecting
                : change is { } c ? new(c.On ? ProjectorState.WarmingUp : ProjectorState.CoolingDown)
                : failure is not null ? new(ProjectorState.Problem, failure.Text, Steady(on))
                : wantedPower is { } wanted && wanted != on ? new(wanted ? ProjectorState.WarmingUp : ProjectorState.CoolingDown)
                : new(Steady(on));
        }
        if (next == status)
            return;
        status = next;
        log($"Projector on {port}: {next.State}{(next.Problem is { } problem ? $" ({problem})" : "")}");
        StatusChanged?.Invoke();
    }

    private ProjectorState Steady(bool on) => !on ? ProjectorState.Off : isBlank ? ProjectorState.Blank : ProjectorState.On;

    /// <summary>The last thing the thread does: a picture hidden by a Test, or one asked back just now, is shown again.</summary>
    private void Close()
    {
        bool showPicture;
        lock (gate)
        {
            showPicture = isTesting || wantedBlank == false;
        }
        try
        {
            if (showPicture && line is not null && isOn == true && clock.Now >= quietUntil)
                Command(InFocusProtocol.Blank(false));
        }
        catch (Exception e) // closing goes on
        {
            log($"Projector on {port}: {e.Message}");
        }
        CloseLine();
    }

    private void CloseLine()
    {
        try
        {
            line?.Dispose();
        }
        catch (Exception e) // an unplugged adapter may throw here too
        {
            log($"Projector on {port}: closing the port failed ({e.Message})");
        }
        line = null;
    }
}
