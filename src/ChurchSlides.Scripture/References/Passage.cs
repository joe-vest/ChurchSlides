namespace ChurchSlides.Scripture.References;

/// <summary>One verse: book number (1-66), chapter and verse.</summary>
public readonly record struct VerseKey(int Book, int Chapter, int Verse);

/// <summary>The verses a reference names, in the order typed, repeats dropped; possibly from several books (C7.1 decision 8).</summary>
public sealed record Passage(IReadOnlyList<VerseKey> Verses);

/// <summary>A parsed reference: a <see cref="Passage"/>, or one error message about the first problem found.</summary>
public sealed record ReferenceResult(Passage? Passage, string? Error)
{
    public static ReferenceResult Failed(string error) => new(null, error);
}
