namespace ChurchSlides.Storage.Tests;

/// <summary>Copying a chosen file into the Library's media folder (C2.6a decision 6; LIB-003).</summary>
public sealed class MediaFilesTests : IDisposable
{
    private readonly TempFolder library = new();
    private readonly TempFolder outside = new();
    private readonly LibraryLayout layout;

    public MediaFilesTests()
    {
        Directory.CreateDirectory(library.Path);
        Directory.CreateDirectory(outside.Path);
        layout = new LibraryLayout(library.Path);
    }

    public void Dispose()
    {
        library.Dispose();
        outside.Dispose();
    }

    private string Source(string name, string content)
    {
        var path = outside.Combine(name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void LIB_003_copies_the_file_into_media_images_and_returns_a_relative_path()
    {
        var result = MediaFiles.Import(layout, Source("logo.png", "one"), MediaFileKind.Image);

        Assert.Null(result.Error);
        Assert.Equal("media/images/logo.png", result.Path!.Value.Value);
        Assert.Equal("one", File.ReadAllText(library.Combine("media", "images", "logo.png")));
        Assert.Equal(["media/images/logo.png"], library.Files());
    }

    [Fact]
    public void LIB_003_audio_goes_into_media_audio()
    {
        var result = MediaFiles.Import(layout, Source("song.mp3", "la"), MediaFileKind.Audio);

        Assert.Equal("media/audio/song.mp3", result.Path!.Value.Value);
    }

    [Fact]
    public void LIB_003_the_same_name_and_content_is_reused_without_a_second_copy()
    {
        MediaFiles.Import(layout, Source("logo.png", "one"), MediaFileKind.Image);

        var again = MediaFiles.Import(layout, Source("logo.png", "one"), MediaFileKind.Image);

        Assert.Equal("media/images/logo.png", again.Path!.Value.Value);
        Assert.Equal(["media/images/logo.png"], library.Files());
    }

    [Fact]
    public void LIB_003_the_same_name_with_other_content_becomes_name_dash_2_and_then_reuses_that()
    {
        MediaFiles.Import(layout, Source("logo.png", "one"), MediaFileKind.Image);
        var other = Source("logo.png", "two");

        var second = MediaFiles.Import(layout, other, MediaFileKind.Image);
        var third = MediaFiles.Import(layout, other, MediaFileKind.Image);
        var fourth = MediaFiles.Import(layout, Source("logo.png", "three"), MediaFileKind.Image);

        Assert.Equal("media/images/logo-2.png", second.Path!.Value.Value);
        Assert.Equal("media/images/logo-2.png", third.Path!.Value.Value);
        Assert.Equal("media/images/logo-3.png", fourth.Path!.Value.Value);
        Assert.Equal("one", File.ReadAllText(library.Combine("media", "images", "logo.png")));
        Assert.Equal("two", File.ReadAllText(library.Combine("media", "images", "logo-2.png")));
    }

    [Fact]
    public void LIB_003_a_file_already_inside_the_library_is_used_where_it_is()
    {
        var inside = library.Combine("pictures", "church logo.png");
        Directory.CreateDirectory(Path.GetDirectoryName(inside)!);
        File.WriteAllText(inside, "here");

        var result = MediaFiles.Import(layout, inside, MediaFileKind.Image);

        Assert.Equal("pictures/church logo.png", result.Path!.Value.Value);
        Assert.Equal(["pictures/church logo.png"], library.Files());
    }

    [Fact]
    public void LIB_003_a_missing_source_gives_an_error_and_no_file()
    {
        var result = MediaFiles.Import(layout, outside.Combine("gone.png"), MediaFileKind.Image);

        Assert.Null(result.Path);
        Assert.NotNull(result.Error);
        Assert.Empty(library.Files());
    }

    // ---- Listing media for clean-up (C10.6 decision 4; LIB-012) ----

    private void Write(string relative, string content)
    {
        var path = library.Combine(relative.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private (string Path, long Bytes)[] Listed() =>
        [.. MediaFiles.List(layout).Select(f => (f.Path.Value, f.Bytes))];

    [Fact]
    public void LIB_012_media_files_are_listed_from_every_subfolder_with_sizes()
    {
        Write("media/images/cross.jpg", "abc");
        Write("media/audio/song.mp3", "12345");
        Write("media/old/deep/slide.png", "1");
        Write("media/images/new.png.copying", "xy");
        Write("media/top.gif", "");
        Write("shows/x.json", "{}");
        Write("pictures/outside.png", "no");

        Assert.Equal(
            [("media/audio/song.mp3", 5L), ("media/images/cross.jpg", 3L), ("media/images/new.png.copying", 2L), ("media/old/deep/slide.png", 1L), ("media/top.gif", 0L)],
            Listed());
    }

    [Fact]
    public void LIB_012_hidden_system_and_dot_files_are_not_listed()
    {
        Write("media/images/cross.jpg", "abc");
        Write("media/images/.sync-meta", "x");
        Write("media/.dropbox/cache.bin", "x");
        Write("media/images/Thumbs.db", "x");
        Write("media/desktop.ini", "x");
        File.SetAttributes(library.Combine("media", "images", "Thumbs.db"), FileAttributes.Hidden | FileAttributes.System);
        File.SetAttributes(library.Combine("media", "desktop.ini"), FileAttributes.Hidden);

        Assert.Equal([("media/images/cross.jpg", 3L)], Listed());
    }

    [Fact]
    public void LIB_012_no_media_folder_lists_nothing() => Assert.Empty(MediaFiles.List(layout));
}
