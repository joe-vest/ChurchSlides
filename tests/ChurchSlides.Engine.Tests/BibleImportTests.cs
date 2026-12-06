using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Scripture;
using ChurchSlides.Scripture.Index;
using ChurchSlides.Storage;

namespace ChurchSlides.Engine.Tests;

/// <summary>Importing a Zefania file into the Library (C7.1 decision 9; SCR-001, SCR-004, SCR-005, LIB-003).</summary>
public sealed class BibleImportTests : IDisposable
{
    private readonly TestLibrary lib = new();
    private readonly string outside = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", Guid.NewGuid().ToString("N"));

    public BibleImportTests() => Directory.CreateDirectory(outside);

    private string CacheFolder => Path.Combine(outside, "cache", "bibles");

    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(outside, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private string[] LibraryFiles() =>
        !Directory.Exists(lib.Root)
            ? []
            : [.. Directory.EnumerateFiles(lib.Root, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(lib.Root, f).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)];

    private string[] CacheFiles() =>
        Directory.Exists(CacheFolder) ? [.. Directory.EnumerateFiles(CacheFolder).Select(Path.GetFileName).Order(StringComparer.Ordinal)!] : [];

    [Fact]
    public void SCR_004_the_default_name_is_the_files_biblename()
    {
        Assert.Equal("King James Version (sample)", BibleImport.DefaultName(Fixture("kjv-sample.xml")));
        Assert.Null(BibleImport.DefaultName(Path.Combine(outside, "missing.xml")));
    }

    [Fact]
    public void SCR_001_SCR_005_import_copies_the_xml_and_writes_the_record_and_the_cache()
    {
        var result = BibleImport.Import(lib.Library, CacheFolder, Fixture("kjv-sample.xml"), "  King James Version ", " KJV ");

        Assert.Null(result.Error);
        var bible = result.Bible!;
        Assert.Equal(("King James Version", "KJV"), (bible.Name, bible.Abbreviation));
        Assert.False(bible.Id.IsEmpty);
        Assert.Equal([$"bibles/{bible.Id}.json", $"bibles/{bible.Id}.xml"], LibraryFiles());
        Assert.Equal(File.ReadAllBytes(Fixture("kjv-sample.xml")), File.ReadAllBytes(BibleFiles.XmlPath(lib.Library.Layout, bible.Id)));
        Assert.Equal(bible, lib.Library.Bibles.Load(bible.Id)!.Result.Value);
        Assert.Equal([$"{bible.Id}.index.json", $"{bible.Id}.verses"], CacheFiles());
    }

    [Fact]
    public void SCR_005_the_cache_built_on_import_fits_the_copied_xml_without_a_rebuild()
    {
        var bible = BibleImport.Import(lib.Library, CacheFolder, Fixture("kjv-sample.xml"), "KJV", "KJV").Bible!;

        var opened = BibleCache.Open(CacheFolder, bible.Id.ToString(), BibleFiles.XmlPath(lib.Library.Layout, bible.Id));

        Assert.Null(opened.Error);
        Assert.False(opened.WasBuilt);
        Assert.NotNull(opened.Bible!.Index.Book(43));
    }

    [Theory]
    [InlineData("broken.xml")]
    [InlineData("not-a-bible.xml")]
    public void SCR_001_a_file_that_isnt_a_bible_copies_nothing_and_saves_nothing(string name)
    {
        var source = name == "broken.xml" ? Fixture(name) : Path.Combine(outside, name);
        if (name == "not-a-bible.xml") File.WriteAllText(source, "<html><body>Hello</body></html>");

        var result = BibleImport.Import(lib.Library, CacheFolder, source, "Broken", "BRK");

        Assert.Null(result.Bible);
        Assert.Contains("isn't a Zefania XML Bible", result.Error);
        Assert.Empty(LibraryFiles());
        Assert.Empty(CacheFiles());
    }

    [Fact]
    public void SCR_001_a_missing_file_says_so()
    {
        var result = BibleImport.Import(lib.Library, CacheFolder, Path.Combine(outside, "gone.xml"), "Gone", "GN");

        Assert.Equal("The file gone.xml can't be found.", result.Error);
        Assert.Empty(LibraryFiles());
    }

    [Theory]
    [InlineData("", "KJV", "Bible: the name is empty.")]
    [InlineData("King James Version", "", "Bible: the abbreviation is empty.")]
    [InlineData("King James Version", "KINGJAMESV1", "Bible: the abbreviation can be at most 10 characters.")]
    public void SCR_004_a_blank_name_or_bad_abbreviation_is_refused_before_anything_is_copied(string name, string abbreviation, string error)
    {
        var result = BibleImport.Import(lib.Library, CacheFolder, Fixture("kjv-sample.xml"), name, abbreviation);

        Assert.Equal(error, result.Error);
        Assert.Empty(LibraryFiles());
        Assert.Empty(CacheFiles());
    }

    [Fact]
    public void SCR_001_importing_the_same_file_twice_gives_two_bibles()
    {
        var first = BibleImport.Import(lib.Library, CacheFolder, Fixture("kjv-sample.xml"), "KJV", "KJV").Bible!;
        var second = BibleImport.Import(lib.Library, CacheFolder, Fixture("kjv-sample.xml"), "KJV again", "KJV2").Bible!;

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, lib.Library.Bibles.LoadAll().Count);
    }
}
