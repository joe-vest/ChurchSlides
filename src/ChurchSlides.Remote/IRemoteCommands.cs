using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.Remote;

/// <summary>
/// What a phone may ask for (REM-005). Called on Kestrel's threads: the App posts each call to the UI thread and runs it
/// on the open session as an Operator command (C8.1 decision 13, FUT-004).
/// </summary>
public interface IRemoteCommands
{
    void Next();

    void Previous();

    /// <summary>Sets the screen, never toggles it (REM-005).</summary>
    void SetScreen(ScreenState screen);

    /// <summary>A tapped slide card, Skipped ones too (REM-011, LIVE-017). Unknown ids do nothing.</summary>
    void GoToSlide(Id<ServiceItem> item, Id<Slide> slide);
}
