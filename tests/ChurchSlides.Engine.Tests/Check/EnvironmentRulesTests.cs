using ChurchSlides.Engine.Check;
using ChurchSlides.Storage.Watching;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

public class EnvironmentRulesTests
{
    [Fact]
    public void LIB_009_one_warning_per_Library_problem()
    {
        var input = Input(Service(1, Day, Ref(100, 10)), Song(10, 1)) with
        {
            LibraryProblems =
            [
                new LibraryProblem(@"shows\a (1).json", ProblemKind.ConflictCopy, "a (1).json looks like a sync conflict copy. It is not loaded."),
                new LibraryProblem(@"shows\b.json", ProblemKind.Unreadable, "b.json could not be read."),
            ],
        };

        var warnings = Run(input, CheckRules.Library);

        Assert.Equal(["a (1).json looks like a sync conflict copy. It is not loaded.", "b.json could not be read."], warnings.Select(w => w.Message));
        Assert.All(warnings, w => Assert.Null(w.ItemId));
    }

    [Fact]
    public void LIVE_002_a_window_placement_warns()
    {
        var input = Input(Service(1, Day, Ref(100, 10)), Song(10, 1)) with { OutputFullScreen = false };

        var w = Assert.Single(Run(input, CheckRules.OutputDisplay));

        Assert.Equal("No second display: the Output will open in a window.", w.Message);
    }

    [Fact]
    public void LIVE_002_full_screen_does_not_warn()
    {
        Assert.Empty(Run(Input(Service(1, Day, Ref(100, 10)), Song(10, 1)), CheckRules.OutputDisplay));
    }
}
