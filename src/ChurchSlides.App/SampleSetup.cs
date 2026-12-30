using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App;

/// <summary>Create sample Library (LIB-010): the sample files, then the Services' Scripture slides made with the App's measure (C7.2 decision 13).</summary>
public static class SampleSetup
{
    /// <summary>The files that weren't written, and why; empty when all went well. <paramref name="writeFiles"/> is <see cref="StarterLibrary.Write"/> unless a test has its own.</summary>
    public static IReadOnlyList<string> Write(FolderLibrary library, string bibleCacheFolder, Func<ILibrary, IReadOnlyList<string>>? writeFiles = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        var problems = (writeFiles ?? StarterLibrary.Write)(library).ToList();
        var canvas = library.Settings.Load().Result.Value?.Canvas ?? new LibrarySettings().Canvas;
        problems.AddRange(ScriptureItems.GenerateMissing(library, bibleCacheFolder, SlideMeasure.Overflowing(canvas)));
        return problems;
    }
}
