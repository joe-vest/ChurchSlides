namespace ChurchSlides.Scripture.References;

/// <summary>One verse: book number (1-66), chapter and verse.</summary>
public readonly record struct VerseKey(int Book, int Chapter, int Verse);

/// <summary>The verses a reference names, in the order typed, repeats dropped; possibly from several books (C7.1 decision 8).</summary>
public sealed record Passage(IReadOnlyList<VerseKey> Verses)
{
    /// <summary>
    /// The verses of each semicolon segment, in order, each starting a new slide (SCR-020). A segment whose verses
    /// all repeat earlier ones is left out. One segment holding every verse unless set.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<VerseKey>> Segments { get; init; } = [Verses];
}

/// <summary>A parsed reference: a <see cref="Passage"/>, or one error message about the first problem found.</summary>
public sealed record ReferenceResult(Passage? Passage, string? Error)
{
    public static ReferenceResult Failed(string error) => new(null, error);
}
