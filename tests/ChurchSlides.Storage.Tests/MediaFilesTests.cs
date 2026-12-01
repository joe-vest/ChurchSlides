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
}
