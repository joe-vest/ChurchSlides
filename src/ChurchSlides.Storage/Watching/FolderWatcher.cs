using ChurchSlides.Domain.Time;

namespace ChurchSlides.Storage.Watching;

/// <summary>
/// The only part of Library watching that touches the real folder: feeds <see cref="FileSystemWatcher"/> events into the
/// debouncer and, on a timer, hands the quiet paths to the <see cref="LibraryMonitor"/>. Events arrive on a background thread
/// (decision 8). It polls for the folder disappearing and coming back, because watcher errors are not reliable for that.
/// </summary>
public sealed class FolderWatcher : IDisposable
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);

    private readonly LibraryMonitor _monitor;
    private readonly IClock _clock;
    private readonly ChangeDebouncer _debouncer;
    private readonly object _gate = new();
    private Timer? _timer;
    private FileSystemWatcher? _watcher;
    private bool _available;
    private bool _needsRescan;
    private bool _disposed;
    private int _ticking;

    public FolderWatcher(LibraryMonitor monitor, IClock clock, TimeSpan? quietPeriod = null)
    {
        _monitor = monitor;
        _clock = clock;
        _debouncer = new ChangeDebouncer(quietPeriod);
    }

    /// <summary>Something changed. Raised on a background thread.</summary>
    public event Action<LibraryUpdate>? Updated;

    /// <summary>The Library folder went away. Raised once; <see cref="Available"/> follows when it is back.</summary>
    public event Action? Unavailable;

    /// <summary>The Library folder is there again. Raised once, before the rescan, also when nothing in it changed (LIB-007).</summary>
    public event Action? Available;

    /// <summary>
    /// A pass failed with something other than a held file (SAFE-006, C9.1 decision 7). Raised on a background thread;
    /// the watcher carries on and looks at everything again next tick.
    /// </summary>
    public event Action<Exception>? Failed;

    /// <summary>Starts watching. The caller runs <see cref="LibraryMonitor.Scan"/> first for the startup state.</summary>
    public void Start()
    {
        lock (_gate)
        {
            if (_timer is not null || _disposed) return;
            _available = Directory.Exists(_monitor.Layout.Root);
            if (_available) CreateWatcher();
            _timer = new Timer(_ => OnTick(), null, Tick, Tick);
        }
    }

    private void CreateWatcher()
    {
        var watcher = new FileSystemWatcher(_monitor.Layout.Root)
        {
            IncludeSubdirectories = true,
            InternalBufferSize = 64 * 1024,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size,
        };
        watcher.Created += (_, e) => Queue(e.FullPath);
        watcher.Changed += (_, e) => Queue(e.FullPath);
        watcher.Deleted += (_, e) => Queue(e.FullPath);
        watcher.Renamed += (_, e) => { Queue(e.OldFullPath); Queue(e.FullPath); };
        watcher.Error += (_, _) => { lock (_gate) _needsRescan = true; }; // buffer overflow: look at everything
        watcher.EnableRaisingEvents = true;
        _watcher = watcher;
    }

    private void Queue(string path)
    {
        lock (_gate) _debouncer.Add(path, _clock.Now);
    }

    private void OnTick()
    {
        if (Interlocked.Exchange(ref _ticking, 1) == 1) return; // a slow pass is still running
        try
        {
            TickOnce();
        }
        catch (Exception ex)
        {
            lock (_gate) _needsRescan = true; // look again next tick
            if (ex is not (IOException or UnauthorizedAccessException)) // a sync tool holding a file is expected
                ReportFailure(ex);
        }
        finally
        {
            Interlocked.Exchange(ref _ticking, 0);
        }
    }

    private void TickOnce()
    {
        var exists = Directory.Exists(_monitor.Layout.Root);
        IReadOnlyList<string> due;
        bool rescan;
        bool wasAvailable;
        var isBack = false;
        lock (_gate)
        {
            if (_disposed) return;
            wasAvailable = _available;
            if (!exists && _available)
            {
                _available = false;
                DisposeWatcher();
            }
            else if (exists && !_available)
            {
                CreateWatcher(); // if the folder goes again just now this throws, and the next tick retries
                _available = true;
                _needsRescan = true;
                isBack = true;
            }
            rescan = _needsRescan && _available;
            if (rescan) _needsRescan = false;
            due = _debouncer.TakeDue(_clock.Now);
        }

        if (!exists)
        {
            if (wasAvailable) Unavailable?.Invoke();
            return;
        }

        if (isBack) Available?.Invoke();
        var update = rescan ? _monitor.Rescan() : due.Count > 0 ? _monitor.Apply(due) : null;
        if (update is { IsEmpty: false }) Updated?.Invoke(update);
    }

    /// <summary>An exception on this timer thread would end the process, so a throwing listener is swallowed here.</summary>
    private void ReportFailure(Exception ex)
    {
        try
        {
            Failed?.Invoke(ex);
        }
        catch (Exception)
        {
            // Nowhere left to report it.
        }
    }

    private void DisposeWatcher()
    {
        _watcher?.Dispose();
        _watcher = null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            DisposeWatcher();
        }
        _timer?.Dispose();
    }
}
