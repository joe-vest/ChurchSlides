using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Remote;

/// <summary>Slide pictures for programs (REM-014). Called on Kestrel's threads; the App looks the slide up on the UI thread.</summary>
public interface IRemotePictures
{
    /// <summary>
    /// The slide's picture as a JPEG, fitting 320×200 when <paramref name="medium"/>, else 160×100. Null when the slide
    /// isn't in the open Service. Fails when it can't be made. May never complete when the app is closing.
    /// </summary>
    Task<byte[]?> GetAsync(Id<ServiceItem> item, Id<Slide> slide, bool medium, CancellationToken cancel);
}
