using System.Text.RegularExpressions;
using ChurchSlides.Domain.Time;

namespace ChurchSlides.Projectors.Tests;

internal sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>
/// An InFocus projector on a serial line, from the old app's emulator (C11.5, Files). It can echo while off (Power
/// Saving mode), refuse, stay silent, take its time to change power, and lose its adapter.
/// </summary>
internal sealed partial class FakeProjector(FakeClock clock) : ISerialLine
{
    private string waiting = "";
    private (bool On, DateTimeOffset At)? change;
    private bool power;

    /// <summary>Everything sent, with the seconds since the start.</summary>
    public List<(double At, string Frame)> Sent { get; } = [];

    public IEnumerable<string> Commands => Sent.Select(s => s.Frame).Where(f => !f.Contains('?', StringComparison.Ordinal));

    public bool Power
    {
        get
        {
            if (change is { } c && clock.Now >= c.At)
                (power, change, Blank) = (c.On, null, false);
            return power;
        }
        set => (power, change) = (value, null);
    }

    public bool Blank { get; set; }

    /// <summary>Off in Power Saving mode: every frame is echoed.</summary>
    public bool EchoesWhenOff { get; set; }

    public bool IsSilent { get; set; }

    /// <summary>How many of the next commands (not questions) are answered with "?" and not done.</summary>
    public int Refusals { get; set; }

    /// <summary>Commands are taken but nothing happens.</summary>
    public bool IgnoresCommands { get; set; }

    /// <summary>Answers come in pieces of one character.</summary>
    public bool Dribbles { get; set; }

    public TimeSpan PowerTakes { get; set; } = TimeSpan.Zero;

    public Exception? OpenFails { get; set; }

    /// <summary>The adapter was unplugged: sending and reading throw.</summary>
    public bool IsUnplugged { get; set; }

    public int Opens { get; private set; }
    public bool IsOpen { get; private set; }

    public void Open()
    {
        Opens++;
        if (OpenFails is { } e)
            throw e;
        IsOpen = true;
    }

    public void Send(string frame)
    {
        Assert.True(IsOpen);
        if (IsUnplugged)
            throw new IOException("The device does not recognize the command.");
        Sent.Add(((clock.Now - new FakeClock().Now).TotalSeconds, frame));
        waiting = ""; // as SerialLine: what came before is thrown away
        waiting += IsSilent ? "" : Answer(frame);
    }

    public string Read(TimeSpan wait)
    {
        if (IsUnplugged)
            throw new IOException("The device does not recognize the command.");
        if (waiting.Length == 0)
        {
            clock.Now += wait;
            return "";
        }
        var piece = Dribbles ? waiting[..1] : waiting;
        waiting = waiting[piece.Length..];
        return piece;
    }

    public void Dispose() => IsOpen = false;

    private string Answer(string frame)
    {
        var wasOff = !Power;
        var match = Frame().Match(frame);
        Assert.True(match.Success, frame);
        var (code, value) = (match.Groups[1].Value, match.Groups[2].Value);
        if (value == "?")
        {
            if (wasOff && EchoesWhenOff)
                return frame;
            return code == "PWR" ? $"(0-1,{(Power ? 1 : 0)})" : $"(0-1,{(Blank ? 1 : 0)})";
        }

        if (Refusals > 0)
        {
            Refusals--;
            return "?";
        }
        if (!IgnoresCommands)
        {
            if (code == "PWR")
                change = (value == "1", clock.Now + PowerTakes);
            else if (code == "BLK" && Power)
                Blank = value == "1";
        }
        return wasOff && EchoesWhenOff ? frame : "";
    }

    [GeneratedRegex(@"^\((PWR|BSS|BLK)([0-9]|\?)\)$")]
    private static partial Regex Frame();
}
