namespace ChurchSlides.Projectors;

/// <summary>
/// One serial port. Every call may block or throw, so only a <see cref="ProjectorLink"/>'s own thread uses it. Tests put
/// a made-up projector here; a port library that misbehaves when an adapter disappears can be replaced here (C11.5, Risks).
/// </summary>
internal interface ISerialLine : IDisposable
{
    void Open();

    /// <summary>Throws away anything received earlier, then sends the frame.</summary>
    void Send(string frame);

    /// <summary>What arrives within <paramref name="wait"/>, as soon as something does; empty when nothing did.</summary>
    string Read(TimeSpan wait);
}
