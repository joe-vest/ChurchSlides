namespace ChurchSlides.Engine.Actions;

/// <summary>
/// A delayed Action waiting for its time (ACT-043): its first command in words ("Next slide", "Go to item 4. Welcome")
/// and when it runs. The operator toolbar shows the soonest one.
/// </summary>
public sealed record PendingAction(string Description, DateTimeOffset DueAt);
