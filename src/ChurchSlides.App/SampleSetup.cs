using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App;

/// <summary>Create sample Library (LIB-004): the sample files, then the sample Service's Scripture slides made with the App's measure (C7.2 decision 13).</summary>
public static class SampleSetup
{
    /// <summary>The files that weren't written, and why; empty when all went well.</summary>
    public static IReadOnlyList<string> Write(FolderLibrary library, string bibleCacheFolder)
    {
        ArgumentNullException.ThrowIfNull(library);
        var problems = SampleLibrary.Write(library).ToList();
        var canvas = library.Settings.Load().Result.Value?.Canvas ?? new LibrarySettings().Canvas;
        problems.AddRange(ScriptureItems.GenerateMissing(library, bibleCacheFolder, SlideMeasure.Overflowing(canvas)));
        return problems;
    }
}
