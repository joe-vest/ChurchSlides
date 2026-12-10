namespace ChurchSlides.App;

/// <summary>
/// One running copy per user session (ARCH 4.3 step 1, C9.1 decision 5). The first copy holds the mutex
/// <c>Local\{name}.SingleInstance</c> and waits on the event <c>Local\{name}.Activate</c> on the thread pool; a second
/// copy lets the first take the foreground, sets the event and exits with no message. The first copy's
/// <c>onActivate</c> runs on a thread-pool thread: it must reach the UI thread itself. Dispose on the thread that claimed it.
/// The installer checks the same mutex (<c>AppMutex</c> in installer/ChurchSlides.iss): keep the names in step.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    public const string AppName = "ChurchSlides";

    private readonly Mutex mutex;
    private readonly EventWaitHandle activate;
    private readonly RegisteredWaitHandle wait;

    private SingleInstance(Mutex mutex, EventWaitHandle activate, Action onActivate)
    {
        this.mutex = mutex;
        this.activate = activate;
        wait = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) => onActivate(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>
    /// The lock when this is the first copy. Null when another copy runs: it has been told to come to the front.
    /// </summary>
    /// <param name="name">The object names' stem; tests pass their own.</param>
    public static SingleInstance? Claim(Action onActivate, string name = AppName)
    {
        // Created (or opened) before the mutex is checked, so a second copy that starts at the same moment still reaches it.
        var activate = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}.Activate");
        var mutex = new Mutex(true, $@"Local\{name}.SingleInstance", out var first);
        if (first)
            return new SingleInstance(mutex, activate, onActivate);

        mutex.Dispose();
        Native.AllowSetForegroundWindow(Native.ASFW_ANY);
        activate.Set();
        activate.Dispose();
        return null;
    }

    public void Dispose()
    {
        wait.Unregister(null);
        activate.Dispose();
        mutex.ReleaseMutex();
        mutex.Dispose();
    }
}
