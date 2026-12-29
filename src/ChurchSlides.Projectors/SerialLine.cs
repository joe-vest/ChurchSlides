using System.Diagnostics;
using System.IO.Ports;
using System.Text;

namespace ChurchSlides.Projectors;

/// <summary>A COM port set the way InFocus asks: 9600 8N1, no handshake, a pause after each character (PRJ-001).</summary>
internal sealed class SerialLine(string portName) : ISerialLine
{
    private readonly SerialPort port = new(portName, 9600, Parity.None, 8, StopBits.One)
    {
        Handshake = Handshake.None,
        Encoding = Encoding.ASCII,
        WriteTimeout = 1500,
        DtrEnable = false,
        RtsEnable = false,
    };

    private readonly byte[] buffer = new byte[256];

    public void Open() => port.Open();

    public void Send(string frame)
    {
        port.DiscardInBuffer();
        foreach (var character in frame)
        {
            port.Write([(byte)character], 0, 1);
            Pause(InFocusProtocol.BetweenCharacters);
        }
        Pause(InFocusProtocol.BetweenCommands);
    }

    public string Read(TimeSpan wait)
    {
        port.ReadTimeout = Math.Max(1, (int)wait.TotalMilliseconds);
        try
        {
            return Encoding.ASCII.GetString(buffer, 0, port.Read(buffer, 0, buffer.Length));
        }
        catch (TimeoutException)
        {
            return "";
        }
    }

    public void Dispose() => port.Dispose();

    /// <summary>Spins: a sleep this short takes up to 15 ms, which would make Black slow. About 30 ms in all for a command.</summary>
    private static void Pause(TimeSpan time)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < time)
            Thread.SpinWait(80);
    }
}

/// <summary>This computer's COM ports, for Settings ▸ Projectors (PRJ-001).</summary>
public static class SerialPorts
{
    /// <summary>COM3 before COM12.</summary>
    public static IReadOnlyList<string> Names() =>
        [.. SerialPort.GetPortNames().Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n.Length).ThenBy(n => n, StringComparer.OrdinalIgnoreCase)];
}
