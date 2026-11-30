namespace ChurchSlides.App;

/// <summary>
/// Keeps the PC and the displays awake while presenting (ARCH 7.5). The setting belongs to the calling thread, so
/// call it from the UI thread only.
/// </summary>
internal sealed class PresentingPower : IDisposable
{
    private bool awake;

    public void Set(bool presenting)
    {
        if (presenting == awake)
            return;
        awake = presenting;
        Native.SetThreadExecutionState(presenting
            ? Native.ES_CONTINUOUS | Native.ES_SYSTEM_REQUIRED | Native.ES_DISPLAY_REQUIRED
            : Native.ES_CONTINUOUS);
    }

    public void Dispose() => Set(false);
}
