using ChurchSlides.App.Settings;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>
/// Settings ▸ Bibles (C7.2b; SCR-001, SCR-004, SCR-005): the Library's Bibles, Import… with the name and abbreviation
/// pre-filled from the file, and editing them. Both save at once, outside the window's Save.
/// </summary>
public sealed class SettingsBiblesViewModelTests : IDisposable
{
    private readonly SettingsHarness h = new();

    public void Dispose() => h.Dispose();

    private SettingsBiblesViewModel Bibles => h.Vm.Bibles;

    /// <summary>A copy of the sample's KJV extract outside the Library, as a file the operator picks.</summary>
    private string KjvFile()
    {
        var path = Path.Combine(h.Outside, "kjv.xml");
        File.Copy(BibleFiles.XmlPath(h.Library.Layout, SampleLibrary.BibleId), path, overwrite: true);
        return path;
    }

    [Fact]
    public void SCR_004_the_tab_lists_the_Bibles_by_name_with_their_abbreviations()
    {
        Assert.Equal([("KJV (sample)", "KJV")], Bibles.Rows.Select(r => (r.Name, r.Abbreviation)));
    }

    [Fact]
    public void SCR_001_SCR_004_Import_offers_the_files_name_and_an_abbreviation_then_adds_the_Bible_to_the_Library()
    {
        h.Prompts.BibleFiles.Enqueue(KjvFile());
        h.Prompts.BibleNames.Enqueue(new BibleNames(" King James ", "KJV1"));

        Bibles.Import();

        Assert.Equal(("Import Bible", "King James Version (sample)", "KJV"), h.Prompts.LastBibleNames);
        var row = Assert.Single(Bibles.Rows, r => r.Name == "King James");
        Assert.Equal("KJV1", row.Abbreviation);
        Assert.Same(row, Bibles.Selected);
        Assert.Contains(h.Loaded.Bibles, b => b.Id == row.Id && b.Abbreviation == "KJV1");
        Assert.True(File.Exists(BibleFiles.XmlPath(h.Library.Layout, row.Id)));
        Assert.Equal("King James", h.Library.Bibles.Load(row.Id)!.Result.Value!.Name);
        Assert.Equal([true], h.BiblesChanged);
        Assert.False(h.Vm.IsDirty); // saved at once, not with the window's Save
    }

    [Fact]
    public void SCR_001_cancelling_either_question_imports_nothing()
    {
        h.Prompts.BibleFiles.Enqueue(null);
        Bibles.Import();
        h.Prompts.BibleFiles.Enqueue(KjvFile());
        h.Prompts.BibleNames.Enqueue(null);
        Bibles.Import();

        Assert.Single(Bibles.Rows);
        Assert.Empty(h.BiblesChanged);
    }

    [Fact]
    public void SCR_005_a_file_that_isnt_a_Bible_is_refused_with_the_reason_and_nothing_is_copied()
    {
        var path = Path.Combine(h.Outside, "notes.xml");
        File.WriteAllText(path, "<notes><note>Hello</note></notes>");
        h.Prompts.BibleFiles.Enqueue(path);
        h.Prompts.BibleNames.Enqueue(new BibleNames("Notes", "N"));

        Bibles.Import();

        Assert.StartsWith("This file isn't a Zefania XML Bible", Assert.Single(h.Prompts.Errors));
        Assert.Single(Bibles.Rows);
        Assert.Single(Directory.GetFiles(h.Library.Layout.BiblesFolder, "*.xml"));
    }

    [Fact]
    public void SCR_004_Edit_renames_the_selected_Bible_and_a_bad_abbreviation_is_refused()
    {
        Bibles.Selected = Bibles.Rows.Single();
        h.Prompts.BibleNames.Enqueue(new BibleNames("King James (extract)", "KJV-X"));

        Bibles.Edit();

        Assert.Equal(("Edit Bible", "KJV (sample)", "KJV"), h.Prompts.LastBibleNames);
        Assert.Equal(("King James (extract)", "KJV-X"), (Bibles.Rows.Single().Name, Bibles.Rows.Single().Abbreviation));
        Assert.Equal("King James (extract)", h.Library.Bibles.Load(SampleLibrary.BibleId)!.Result.Value!.Name);
        Assert.Equal("KJV-X", h.Loaded.FindBible(SampleLibrary.BibleId)!.Abbreviation);

        h.Prompts.BibleNames.Enqueue(new BibleNames("King James", "MUCH TOO LONG"));
        Bibles.Edit();

        Assert.Equal($"Bible: the abbreviation can be at most {Bible.MaxAbbreviationLength} characters.", Assert.Single(h.Prompts.Errors));
        Assert.Equal("KJV-X", Bibles.Rows.Single().Abbreviation);
    }

    [Theory]
    [InlineData("English Standard Version", "ESV")]
    [InlineData("King James Version (sample)", "KJV")]
    [InlineData("NKJV", "NKJV")]
    [InlineData("the holy bible", "the holy b")]
    public void SCR_004_the_offered_abbreviation_is_the_capitals_initials_else_the_name_cut_to_fit(string name, string abbreviation)
    {
        Assert.Equal(abbreviation, SettingsBiblesViewModel.Abbreviate(name));
    }
}
