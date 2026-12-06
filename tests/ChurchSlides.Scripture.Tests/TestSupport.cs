using ChurchSlides.Scripture.Index;

namespace ChurchSlides.Scripture.Tests;

/// <summary>A fresh empty folder per test, deleted afterwards. The name has spaces and accents on purpose.</summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder() =>
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ChurchSlidesTests", Guid.NewGuid().ToString("N"), "Église de Paix");

    public string Path { get; }

    public string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    /// <summary>Writes <paramref name="content"/> to a new file in the folder and returns its path.</summary>
    public string Write(string name, string content)
    {
        Directory.CreateDirectory(Path);
        var path = Combine(name);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        try { Directory.Delete(System.IO.Path.GetDirectoryName(Path)!, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}

internal static class Fixtures
{
    public static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public static string KjvSample => Path("kjv-sample.xml");

    /// <summary>Opens a copy of <paramref name="xmlPath"/> through a cache in <paramref name="folder"/>.</summary>
    public static BibleCache Open(TempFolder folder, string xmlPath)
    {
        var copy = folder.Combine("bible.xml");
        Directory.CreateDirectory(folder.Path);
        File.Copy(xmlPath, copy, overwrite: true);
        var result = BibleCache.Open(folder.Combine("cache"), "test", copy);
        Assert.Null(result.Error);
        return result.Bible!;
    }

    /// <summary>A small Zefania file from (book, chapter, verse, text) rows.</summary>
    public static string Zefania(params (int Book, int Chapter, int Verse, string Text)[] verses)
    {
        var books = verses.GroupBy(v => v.Book).Select(b =>
            $"<BIBLEBOOK bnumber=\"{b.Key}\">" + string.Concat(b.GroupBy(v => v.Chapter).Select(c =>
                $"<CHAPTER cnumber=\"{c.Key}\">" + string.Concat(c.Select(v => $"<VERS vnumber=\"{v.Verse}\">{v.Text}</VERS>")) + "</CHAPTER>"))
            + "</BIBLEBOOK>");
        return "<?xml version=\"1.0\"?><XMLBIBLE biblename=\"Small\">" + string.Concat(books) + "</XMLBIBLE>";
    }
}
