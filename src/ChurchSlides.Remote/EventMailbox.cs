namespace ChurchSlides.Remote;

/// <summary>
/// One phone's unsent events: only the latest of each kind is kept, so a slow phone gets the newest state and memory
/// stays bounded (C8.1 decision 12). Thread-safe.
/// </summary>
internal sealed class EventMailbox
{
    private readonly Lock gate = new();
    private readonly List<(string Kind, string Data)> pending = [];
    private readonly SemaphoreSlim signal = new(0, 1);

    public void Post(string kind, string data)
    {
        lock (gate)
        {
            var i = pending.FindIndex(e => e.Kind == kind);
            if (i >= 0)
                pending[i] = (kind, data);
            else
                pending.Add((kind, data));
            if (signal.CurrentCount == 0)
                signal.Release();
        }
    }

    /// <summary>Everything unsent, oldest kind first, and empties the mailbox.</summary>
    public (string Kind, string Data)[] Take()
    {
        lock (gate)
        {
            var events = pending.ToArray();
            pending.Clear();
            return events;
        }
    }

    /// <summary>True when something was posted within <paramref name="timeout"/>.</summary>
    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancel) => signal.WaitAsync(timeout, cancel);
}
