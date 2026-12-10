using ChurchSlides.Storage;

namespace ChurchSlides.Storage.Tests;

/// <summary>Reading a FreeShow data folder for import (C10.8a decision 1; IMP-001). Small made-up files.</summary>
public sealed class FreeShowFolderTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "ChurchSlidesFreeShowTests", Guid.NewGuid().ToString("N"));

    public FreeShowFolderTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static string Show(string name, string category = "c1", string global = "verse") => $$"""
        ["id", {
          "name": "{{name}}", "category": "{{category}}",
          "settings": { "activeLayout": "L" },
          "meta": {},
          "layouts": { "L": { "name": "Default", "slides": [ { "id": "a" } ] } },
          "slides": { "a": { "group": "", "globalGroup": "{{global}}", "color": null,
                             "items": [ { "lines": [ { "text": [ { "style": "", "value": "words" } ] } ] } ] } }
        }]
        """;

    private const string Settings = """
        {
          "categories": {
            "c1": { "name": "Songs with Audio", "icon": "song" },
            "scripture": { "name": "category.scripture", "default": true }
          },
          "groups": {
            "verse": { "name": "verse", "default": true, "color": "#5825f5" },
            "g1": { "name": "Ending Hymn", "color": "#00ff00" }
          }
        }
        """;

    private string Write(string relative, string text)
    {
        var path = Path.Combine(root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void IMP_001_reads_the_shows_subfolder_or_the_folder_itself()
    {
        Write("Shows/B Song.show", Show("B Song"));
        Write("Shows/A Song.show", Show("A Song"));
        Write("Shows/notes.txt", "not a show");

        var fromRoot = FreeShowFolder.Read(root, keepEmphasis: false);
        var fromShows = FreeShowFolder.Read(Path.Combine(root, "Shows"), keepEmphasis: false);

        Assert.Equal(["A Song.show", "B Song.show"], fromRoot.Shows.Select(s => s.FileName));
        Assert.Equal(["A Song", "B Song"], fromRoot.Shows.Select(s => s.Show!.Title));
        Assert.Equal(fromRoot.Shows.Select(s => s.FileName), fromShows.Shows.Select(s => s.FileName));
    }

    [Fact]
    public void IMP_001_group_and_category_names_come_from_settings()
    {
        Write("Config/settings_synced.json", Settings);
        Write("Shows/A.show", Show("A", global: "g1"));
        Write("Shows/B.show", Show("B", category: "scripture"));

        foreach (var folder in new[] { root, Path.Combine(root, "Shows") })
        {
            var contents = FreeShowFolder.Read(folder, keepEmphasis: false);

            Assert.Equal("Ending Hymn", contents.Shows[0].Show!.Slides[0].Label);
            Assert.Equal(["Songs with Audio", "Scripture"], contents.Shows.Select(s => s.Show!.CategoryName));
            Assert.Equal(["Scripture", "Songs with Audio"], contents.CategoryNames.AsEnumerable());
        }
    }

    [Fact]
    public void IMP_001_no_settings_file_uses_freeshow_defaults()
    {
        Write("Shows/A.show", Show("A", global: "pre_chorus"));

        var show = Assert.Single(FreeShowFolder.Read(root, keepEmphasis: false).Shows).Show!;

        Assert.Equal("Pre-Chorus", show.Slides[0].Label);
        Assert.Null(show.CategoryName);
    }

    [Fact]
    public void IMP_001_an_unreadable_settings_file_uses_freeshow_defaults()
    {
        Write("Config/settings_synced.json", "{ broken");
        Write("Shows/A.show", Show("A"));

        Assert.Equal("Verse", Assert.Single(FreeShowFolder.Read(root, keepEmphasis: false).Shows).Show!.Slides[0].Label);
    }

    [Fact]
    public void IMP_001_an_unreadable_file_is_listed_with_its_problem()
    {
        Write("Shows/Bad.show", "{ not json");
        Write("Shows/Good.show", Show("Good"));

        var shows = FreeShowFolder.Read(root, keepEmphasis: false).Shows;

        Assert.Equal(["Bad.show", "Good.show"], shows.Select(s => s.FileName));
        Assert.Null(shows[0].Show);
        Assert.Equal(FreeShowFolder.CantBeRead, shows[0].Problem);
        Assert.Null(shows[1].Problem);
    }

    [Fact]
    public void IMP_001_a_missing_folder_lists_nothing()
    {
        Assert.Empty(FreeShowFolder.Read(Path.Combine(root, "gone"), keepEmphasis: false).Shows);
    }
}
