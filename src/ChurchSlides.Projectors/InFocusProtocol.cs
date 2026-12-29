using System.Text.RegularExpressions;

namespace ChurchSlides.Projectors;

/// <summary>What came back for one frame. <see cref="None"/>: nothing whole yet.</summary>
internal enum ProjectorAnswer { None, No, Yes, Echo, Refused }

/// <summary>
/// The InFocus RS-232 commands this app uses and how their answers read (PRJ-001). The times are InFocus's, except the
/// ones C11.5 decisions 5 and 6 chose; church hardware may move them, so they are all here.
/// </summary>
internal static partial class InFocusProtocol
{
    public const string AskPower = "(PWR?)";
    public const string AskBlank = "(BLK?)";

    /// <summary>Blank shows black, not the projector's blue or its logo. Sent before <see cref="Blank"/>.</summary>
    public const string BlankIsBlack = "(BSS3)";

    /// <summary>InFocus: nothing may be sent for 10 s after power on or off.</summary>
    public static readonly TimeSpan PowerQuiet = TimeSpan.FromSeconds(10);

    /// <summary>How long power on or off may take before it is a problem.</summary>
    public static readonly TimeSpan PowerLimit = TimeSpan.FromSeconds(60);

    /// <summary>Between questions while waiting for a change, and before a second try.</summary>
    public static readonly TimeSpan Retry = TimeSpan.FromSeconds(2);

    /// <summary>Between questions otherwise, so a change by the projector's own remote shows up.</summary>
    public static readonly TimeSpan AskAgain = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan AnswerWait = TimeSpan.FromMilliseconds(1500);

    /// <summary>A command has no answer, only "?" when it is refused.</summary>
    public static readonly TimeSpan RefusalWait = TimeSpan.FromMilliseconds(250);

    public static readonly TimeSpan BetweenCharacters = TimeSpan.FromMilliseconds(2);

    public static readonly TimeSpan BetweenCommands = TimeSpan.FromMilliseconds(5);

    public static string Power(bool on) => on ? "(PWR1)" : "(PWR0)";

    public static string Blank(bool on) => on ? "(BLK1)" : "(BLK0)";

    /// <summary>
    /// The first whole answer to <paramref name="sent"/> in what was received so far: a range and value such as (0-1,1),
    /// the frame itself (a projector that is off in Power Saving mode echoes), or "?" (refused). Anything else is noise.
    /// </summary>
    public static ProjectorAnswer Read(string sent, string received)
    {
        foreach (Match match in Unit().Matches(received))
        {
            if (match.ValueSpan is "?" or "(?)")
                return ProjectorAnswer.Refused;
            if (match.Value == sent)
                return ProjectorAnswer.Echo;
            switch (match.Groups["value"].Value)
            {
                case "0": return ProjectorAnswer.No;
                case "1": return ProjectorAnswer.Yes;
            }
        }
        return ProjectorAnswer.None;
    }

    // An answer, any other whole frame, the start of a frame (so its "?" isn't a refusal), or a "?" by itself.
    [GeneratedRegex(@"\(\s*\d+\s*-\s*\d+\s*,\s*(?<value>\d+)\s*\)|\([^()]*\)|\([^()]*|\?")]
    private static partial Regex Unit();
}
