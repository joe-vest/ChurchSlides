using System.Text.Json.Nodes;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.Storage.Tests;

/// <summary>Bibles in the Library (C7.1b): <c>bibles/{id}.json</c> beside the original <c>bibles/{id}.xml</c>.</summary>
public sealed class BibleFilesTests : IDisposable
{
    private readonly TempFolder library = new();
    private readonly TempFolder outside = new();

    public BibleFilesTests()
    {
        Directory.CreateDirectory(library.Path);
        Directory.CreateDirectory(outside.Path);
    }

    public void Dispose()
    {
        library.Dispose();
        outside.Dispose();
    }

    private static Bible Esv(int n = 8) => new() { Id = Samples.I<Bible>(n), Name = "English Standard Version", Abbreviation = "ESV" };

    [Fact]
    public void LIB_002_SCR_004_a_bible_round_trips_through_bibles_id_json()
    {
        var lib = new FolderLibrary(library.Path);
        var bible = Esv();

        var saved = lib.Bibles.Save(bible, expected: null);
        var loaded = lib.Bibles.Load(bible.Id);

        Assert.Equal(SaveOutcome.Saved, saved.Outcome);
        Assert.Equal([$"bibles/{bible.Id}.json"], library.Files());
        Assert.Equal(bible, loaded!.Result.Value);
        Assert.True(loaded.NameMatchesId);
        Assert.Single(lib.Bibles.LoadAll());
    }

    [Theory]
    [InlineData("", "ESV", "Bible: the name is empty.")]
    [InlineData("  ", "ESV", "Bible: the name is empty.")]
    [InlineData("English Standard Version", "", "Bible: the abbreviation is empty.")]
    [InlineData("English Standard Version", " ", "Bible: the abbreviation is empty.")]
    [InlineData("English Standard Version", "ABCDEFGHIJK", "Bible: the abbreviation can be at most 10 characters.")]
    public void SCR_004_saving_refuses_a_blank_name_or_a_blank_or_long_abbreviation(string name, string abbreviation, string problem)
    {
        var lib = new FolderLibrary(library.Path);

        var saved = lib.Bibles.Save(Esv() with { Name = name, Abbreviation = abbreviation }, expected: null);

        Assert.Equal(SaveOutcome.Invalid, saved.Outcome);
        Assert.Equal([problem], saved.Problems);
        Assert.Empty(library.Files());
    }

    [Fact]
    public void SCR_004_ten_characters_and_an_empty_id_are_checked()
    {
        Assert.Empty(SaveValidation.Validate(Esv() with { Abbreviation = "ABCDEFGHIJ" }));
        Assert.Equal(["Bible: the Id is empty."], SaveValidation.Validate(Esv() with { Id = default }));
    }

    [Fact]
    public void LIB_003_the_record_holds_no_path()
    {
        var lib = new FolderLibrary(library.Path);
        var bible = Esv();
        lib.Bibles.Save(bible, null);

        var data = JsonNode.Parse(File.ReadAllText(library.Combine("bibles", $"{bible.Id}.json")))!["data"]!.AsObject();

        Assert.Equal(["id", "name", "abbreviation"], data.Select(p => p.Key));
    }

    [Fact]
    public void SCR_001_copy_in_puts_the_xml_at_bibles_id_xml_through_a_temp_name()
    {
        var layout = new LibraryLayout(library.Path);
        var source = outside.Combine("esv.xml");
        File.WriteAllText(source, "<XMLBIBLE/>");
        var id = Samples.I<Bible>(8);

        var path = BibleFiles.CopyIn(layout, source, id);

        Assert.Equal(library.Combine("bibles", $"{id}.xml"), path);
        Assert.Equal(BibleFiles.XmlPath(layout, id), path);
        Assert.Equal([$"bibles/{id}.xml"], library.Files());
        Assert.Equal("<XMLBIBLE/>", File.ReadAllText(path));
    }

    [Fact]
    public void LIB_009_bible_json_files_are_objects_and_xml_files_are_ignored()
    {
        var layout = new LibraryLayout(library.Path);
        var id = Samples.I<Bible>(8).Value;

        var json = LibraryFileNames.Classify(layout, library.Combine("bibles", $"{id}.json"));
        var xml = LibraryFileNames.Classify(layout, library.Combine("bibles", $"{id}.xml"));
        var copy = LibraryFileNames.Classify(layout, library.Combine("bibles", $"{id} (1).json"));

        Assert.Equal((LibraryFileClass.ObjectFile, LibraryFileKind.Bible, id), (json.Class, json.Kind, json.Id));
        Assert.Equal(LibraryFileClass.Ignored, xml.Class);
        Assert.Equal((LibraryFileClass.Misnamed, LibraryFileKind.Bible, ProblemKind.ConflictCopy), (copy.Class, copy.Kind, copy.Problem));
    }

    [Fact]
    public void LIB_007_LIB_009_the_monitor_reports_bibles_and_their_conflict_copies()
    {
        var mine = new FolderLibrary(library.Path);
        var other = new FolderLibrary(library.Path);
        var bible = Esv();
        Assert.True(other.Bibles.Save(bible, null).Succeeded);
        File.Copy(library.Combine("bibles", $"{bible.Id}.json"), library.Combine("bibles", $"{bible.Id} (1).json"));
        File.WriteAllText(library.Combine("bibles", $"{bible.Id}.xml"), "<XMLBIBLE/>");

        var update = mine.Monitor.Scan();

        Assert.Equal([(LibraryFileKind.Bible, (Guid?)bible.Id.Value, ChangeType.Added)], update.Changes.Select(c => (c.Kind, c.Id, c.Type)));
        Assert.Equal([ProblemKind.ConflictCopy], update.Problems.Select(p => p.Kind));
    }

    [Fact]
    public void LIB_009_two_bible_files_holding_one_id_load_only_the_one_named_after_it()
    {
        var mine = new FolderLibrary(library.Path);
        var bible = Esv();
        Assert.True(mine.Bibles.Save(bible, null).Succeeded);
        var otherId = Samples.I<Bible>(9);
        File.Copy(library.Combine("bibles", $"{bible.Id}.json"), library.Combine("bibles", $"{otherId}.json"));

        var update = mine.Monitor.Scan();

        Assert.Equal([bible.Id.Value], update.Changes.Select(c => c.Id!.Value));
        Assert.Equal([ProblemKind.CopiedFile], update.Problems.Select(p => p.Kind));
    }
}
