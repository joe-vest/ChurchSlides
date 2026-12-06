namespace ChurchSlides.Engine.Check;

/// <summary>One warning per Library problem (LIB-009); the target is the file's path.</summary>
internal sealed class LibraryRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) =>
        context.Input.LibraryProblems.Select(p => new CheckWarning(CheckRules.Library, p.Path.ToLowerInvariant(), p.Message));
}

/// <summary>The Output won't be full screen on a second display (LIVE-002, C6.2 decision 9).</summary>
internal sealed class OutputDisplayRule : ICheckRule
{
    public IEnumerable<CheckWarning> Check(CheckContext context) => context.Input.OutputFullScreen
        ? []
        : [new CheckWarning(CheckRules.OutputDisplay, "output", "No second display: the Output will open in a window.")];
}
