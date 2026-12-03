namespace ChurchSlides.Engine.Actions;

/// <summary>
/// The loop guard's sliding window (ACT-040, C5.2 decision 8): the slide changes Actions made in the last second.
/// Operator input empties it.
/// </summary>
internal sealed class LoopGuard
{
    public const int MaxChanges = 20;

    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);
    private readonly Queue<DateTimeOffset> _changes = new();

    /// <summary>Another change now would be more than <see cref="MaxChanges"/> within a second.</summary>
    public bool IsFull(DateTimeOffset now)
    {
        while (_changes.TryPeek(out var at) && now - at >= Window) _changes.Dequeue();
        return _changes.Count >= MaxChanges;
    }

    public void Count(DateTimeOffset now) => _changes.Enqueue(now);

    public void Clear() => _changes.Clear();
}
