using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.Remote;

/// <summary>
/// What a phone or a program may ask for (REM-005, REM-013). Called on Kestrel's threads: the App posts each call to the UI thread and runs it
/// on the open session as an Operator command (C8.1 decision 13, FUT-004).
/// </summary>
public interface IRemoteCommands
{
    void Next();

    void Previous();

    /// <summary>
    /// Completes once every command asked for before it has run and its state is published, so a program's move can be
    /// answered with where it landed (C11.4 decision 10). May never complete when the app is closing.
    /// </summary>
    Task Settled();

    /// <summary>Sets the screen, never toggles it (REM-005).</summary>
    void SetScreen(ScreenState screen);

    /// <summary>A tapped slide card, Skipped ones too (REM-011, LIVE-017). Unknown ids do nothing.</summary>
    void GoToSlide(Id<ServiceItem> item, Id<Slide> slide);
}
