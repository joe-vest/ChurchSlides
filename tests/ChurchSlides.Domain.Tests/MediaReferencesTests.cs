using ChurchSlides.Domain.Model;
using static ChurchSlides.Domain.Tests.Fx;

namespace ChurchSlides.Domain.Tests;

/// <summary>Which media files the Library uses, for cleaning up unused media (C10.6 decision 1; LIB-012).</summary>
public class MediaReferencesTests
{
    private static LibraryRelativePath P(string path) => LibraryRelativePath.Create(path);

    private static Background Image(string path) => new() { Kind = MediaKind.Image, MediaPath = P(path) };

    private static SlidePictureBox Pic(string path) => new() { Geometry = new(0, 0, 0.2, 0.2), MediaPath = P(path) };

    private static Show PictureShow() => ShowOf(
    [
        SlideOf(1) with { BackgroundOverride = Image("media/images/sky.jpg") },
        SlideOf(2) with { PictureBoxes = [Pic("media/images/cross.png")] },
    ]) with
    { Audio = new AudioTrack { MediaPath = P("media/audio/song.mp3") } };

    private static string[] Paths(IEnumerable<LibraryRelativePath> paths) => [.. paths.Select(p => p.Value).Order(StringComparer.Ordinal)];

    [Fact]
    public void LIB_012_a_shows_background_override_picture_box_and_audio_are_used()
    {
        Assert.Equal(
            ["media/audio/song.mp3", "media/images/cross.png", "media/images/sky.jpg"],
            Paths(MediaReferences.Of(PictureShow())));
        Assert.Empty(MediaReferences.Of(ShowOf([SlideOf(1)])));
    }

    [Fact]
    public void LIB_012_a_templates_background_and_picture_boxes_are_used()
    {
        var template = Tpl(1) with { Background = Image("media/images/bg.jpg"), PictureBoxes = [Pic("media/images/logo.png")] };

        Assert.Equal(["media/images/bg.jpg", "media/images/logo.png"], Paths(MediaReferences.Of(template)));
        Assert.Empty(MediaReferences.Of(Tpl(2)));
    }

    [Fact]
    public void LIB_012_shows_inside_show_copies_and_scripture_items_are_used()
    {
        var copy = new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = PictureShow() };
        var scripture = new ScriptureItem
        {
            Id = I<ServiceItem>(2),
            Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "John 3:16" },
            Generated = ShowOf([SlideOf(1) with { BackgroundOverride = Image("media/images/scroll.jpg") }]),
        };
        var reference = new ShowReferenceItem { Id = I<ServiceItem>(3), ShowId = I<Show>(9) };
        string[] expected = ["media/audio/song.mp3", "media/images/cross.png", "media/images/scroll.jpg", "media/images/sky.jpg"];

        Assert.Equal(expected, Paths(MediaReferences.Of(ServiceWith() with { Items = [copy, scripture, reference] })));
        Assert.Equal(expected, Paths(MediaReferences.Of(new ServiceTemplate { Id = I<ServiceTemplate>(1), Items = [copy, scripture, reference] })));
    }

    [Fact]
    public void LIB_012_the_logo_is_used()
    {
        Assert.Equal(["media/images/logo.png"], Paths(MediaReferences.Of(new LibrarySettings { LogoPath = P("media/images/logo.png") })));
        Assert.Empty(MediaReferences.Of(new LibrarySettings()));
    }

    [Fact]
    public void LIB_012_paths_match_ignoring_case_and_separators()
    {
        var used = new UsedMedia();
        used.AddRange(MediaReferences.Of(PictureShow()));

        Assert.True(used.Contains(P(@"Media\Images\SKY.jpg")));
        Assert.True(used.Contains(P("media/audio/Song.MP3")));
        Assert.False(used.Contains(P("media/images/other.jpg")));
    }
}
