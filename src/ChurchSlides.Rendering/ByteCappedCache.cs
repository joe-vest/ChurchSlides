namespace ChurchSlides.Rendering;

/// <summary>
/// A least-recently-used cache capped by bytes, so memory stays predictable (PLT-005). An item
/// larger than the cap is not kept. Thread-safe.
/// </summary>
internal sealed class ByteCappedCache<TKey, TValue>(long maxBytes, Func<TValue, long> sizeOf, IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value, long Bytes)>> index = new(comparer);
    private readonly LinkedList<(TKey Key, TValue Value, long Bytes)> order = new(); // most recent first
    private readonly Lock gate = new();
    private long bytes;

    public long Bytes
    {
        get { lock (gate) return bytes; }
    }

    public bool TryGet(TKey key, out TValue value)
    {
        lock (gate)
        {
            if (index.TryGetValue(key, out var node))
            {
                order.Remove(node);
                order.AddFirst(node);
                value = node.Value.Value;
                return true;
            }
        }
        value = default!;
        return false;
    }

    public void Add(TKey key, TValue value)
    {
        var size = sizeOf(value);
        lock (gate)
        {
            if (index.Remove(key, out var old))
            {
                order.Remove(old);
                bytes -= old.Value.Bytes;
            }
            if (size > maxBytes)
                return;
            while (bytes + size > maxBytes && order.Last is { } last)
            {
                order.RemoveLast();
                index.Remove(last.Value.Key);
                bytes -= last.Value.Bytes;
            }
            index[key] = order.AddFirst((key, value, size));
            bytes += size;
        }
    }
}
