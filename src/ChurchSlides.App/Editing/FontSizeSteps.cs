namespace ChurchSlides.App.Editing;

/// <summary>
/// The size list shared by the Show editor and the Template editor, and the larger / smaller steps (SLD-021c):
/// through the list, by 2 below it (down to the minimum) and by 20 above it (up to the maximum).
/// </summary>
public static class FontSizeSteps
{
    public static readonly double[] Sizes = [24, 28, 32, 36, 40, 48, 56, 64, 72, 80, 90, 100, 110, 120, 140, 160];

    private const double BelowStep = 2;
    private const double AboveStep = 20;

    /// <summary>The next size from <paramref name="points"/>; <paramref name="direction"/> above 0 is larger, otherwise smaller.</summary>
    public static double Step(double points, int direction)
    {
        points = Math.Round(points, 2); // sizes stored as fractions of the canvas come back a hair off
        var first = Sizes[0];
        var last = Sizes[^1];
        double next;
        if (direction > 0)
        {
            next = points >= last ? points + AboveStep
                : points < first ? Math.Min(points + BelowStep, first)
                : Sizes.First(s => s > points);
        }
        else
        {
            next = points > last ? Math.Max(points - AboveStep, last)
                : points <= first ? points - BelowStep
                : Sizes.Last(s => s < points);
        }
        return Math.Clamp(next, SlideTextEditor.MinFontSize, SlideTextEditor.MaxFontSize);
    }
}
