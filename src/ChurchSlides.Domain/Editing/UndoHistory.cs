namespace ChurchSlides.Domain.Editing;

/// <summary>A value and where the caret was when it was recorded.</summary>
public sealed record UndoSnapshot<T, TCaret>(T Value, TCaret Caret);

/// <summary>
/// The editors' undo (D-2, ARCH 8.2, SAFE-003): snapshots of the whole value, recorded on typing pauses and after
/// each command. Values compare by a caller-given key (for a Show, its JSON), so recording an unchanged value only
/// moves the caret. The oldest snapshots drop off past the capacity.
/// </summary>
public sealed class UndoHistory<T, TCaret>(int capacity, Func<T, string> key)
{
    /// <summary>Oldest first; the last one is the current state.</summary>
    private readonly List<(UndoSnapshot<T, TCaret> Snapshot, string Key)> done = [];
    private readonly Stack<(UndoSnapshot<T, TCaret> Snapshot, string Key)> undone = new();

    public UndoSnapshot<T, TCaret> Current => done.Count > 0 ? done[^1].Snapshot : throw new InvalidOperationException("Reset the history first.");

    public bool CanUndo => done.Count > 1;

    public bool CanRedo => undone.Count > 0;

    public void Reset(T value, TCaret caret)
    {
        done.Clear();
        undone.Clear();
        done.Add((new(value, caret), key(value)));
    }

    /// <summary>Records a new step if the value changed (and clears Redo), else only updates the caret. True when a step was added.</summary>
    public bool Record(T value, TCaret caret)
    {
        var entry = (Snapshot: new UndoSnapshot<T, TCaret>(value, caret), Key: key(value));
        if (done.Count > 0 && done[^1].Key == entry.Key)
        {
            done[^1] = entry;
            return false;
        }
        done.Add(entry);
        if (done.Count > capacity) done.RemoveAt(0);
        undone.Clear();
        return true;
    }

    /// <summary>The snapshot to go back to, or null when there is none.</summary>
    public UndoSnapshot<T, TCaret>? Undo()
    {
        if (!CanUndo) return null;
        undone.Push(done[^1]);
        done.RemoveAt(done.Count - 1);
        return done[^1].Snapshot;
    }

    public UndoSnapshot<T, TCaret>? Redo()
    {
        if (!undone.TryPop(out var entry)) return null;
        done.Add(entry);
        return entry.Snapshot;
    }
}
