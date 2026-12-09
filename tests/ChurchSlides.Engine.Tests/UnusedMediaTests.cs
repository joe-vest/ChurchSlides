using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage.Local;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Finding the media files nothing uses, from the Library files and this computer's drafts (C10.6 decisions 2-4; LIB-012).</summary>
public sealed class UnusedMediaTests : IDisposable
{
    private readonly TestLibrary lib = new();
    private readonly string localRoot = Path.Combine(Path.GetTempPath(), "ChurchSlidesEngineTests", Guid.NewGuid().ToString("N"));
    private readonly FileDraftStore drafts;

    public UnusedMediaTests() => drafts = new FileDraftStore(new LocalDataPaths(localRoot));

    public void Dispose()
    {
        lib.Dispose();
        try { Directory.Delete(localRoot, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static LibraryRelativePath P(string path) => LibraryRelativePath.Create(path);

    private static Background Image(string path) => new() { Kind = MediaKind.Image, MediaPath = P(path) };

    private void Media(params string[] paths)
    {
        foreach (var path in paths)
        {
            var full = P(path).ResolveUnder(lib.Root);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, path);
        }
    }

    private void Damaged(params string[] relative)
    {
        foreach (var path in relative)
        {
            var full = P(path).ResolveUnder(lib.Root);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, "{ damaged");
        }
    }

    private MediaScan Scan() => UnusedMedia.Find(lib.Library, drafts);

    private string[] Unused() => [.. Scan().Unused.Select(f => f.Path.Value)];

    private static Show ShowUsing(int id, string path) =>
        Show(id, 1) with { Slides = [Slide(1, "x") with { BackgroundOverride = Image(path) }] };

    [Fact]
    public void LIB_012_a_file_nothing_uses_is_unused_and_a_used_one_is_not()
    {
        Media("media/images/show.jpg", "media/images/picture.png", "media/audio/song.mp3", "media/images/template.jpg",
            "media/images/copy.jpg", "media/images/scripture.jpg", "media/images/morning.jpg", "media/images/logo.png",
            "media/images/old.jpg", "media/audio/old.mp3");
        var show = ShowUsing(10, "media/images/show.jpg") with { Audio = new AudioTrack { MediaPath = P("media/audio/song.mp3") } };
        show = show with { Slides = [show.Slides[0] with { PictureBoxes = [new() { Geometry = new(0, 0, 1, 1), MediaPath = P("media/images/picture.png") }] }] };
        var scripture = new ScriptureItem
        {
            Id = I<ServiceItem>(2),
            Scripture = new ScriptureSpec { BibleId = "kjv", Reference = "John 3:16" },
            Generated = ShowUsing(30, "media/images/scripture.jpg"),
        };
        lib.With(
            Template() with { Background = Image("media/images/template.jpg") },
            show,
            Service(3, new DateOnly(2026, 12, 13), new ShowCopyItem { Id = I<ServiceItem>(1), LocalShow = ShowUsing(20, "media/images/copy.jpg") }, scripture),
            new ServiceTemplate { Id = I<ServiceTemplate>(4), Name = "Morning", Items = [new ShowCopyItem { Id = I<ServiceItem>(5), LocalShow = ShowUsing(21, "media/images/morning.jpg") }] },
            Settings() with { LogoPath = P("media/images/logo.png") });

        var scan = Scan();

        Assert.Equal(["media/audio/old.mp3", "media/images/old.jpg"], scan.Unused.Select(f => f.Path.Value));
        Assert.Equal(10, scan.MediaCount);
        Assert.Empty(scan.Unreadable);
        Assert.Equal("media/audio/old.mp3".Length, scan.Unused[0].Bytes);
    }

    [Fact]
    public void LIB_012_a_draft_keeps_its_media_used()
    {
        Media("media/images/edited.jpg", "media/images/new-show.jpg", "media/images/old.jpg");
        var saved = Show(10, 1);
        lib.With(Template(), saved);
        drafts.Save(DraftKind.Show, saved.Id.Value, VersionedFile.Serialize(ShowUsing(10, "media/images/edited.jpg")), null);
        drafts.Save(DraftKind.Show, I<Show>(11).Value, VersionedFile.Serialize(ShowUsing(11, "media/images/new-show.jpg")), null); // never saved
        var template = Template() with { Id = I<Template>(12), Background = Image("media/images/old.jpg") };
        drafts.Save(DraftKind.Template, template.Id.Value, VersionedFile.Serialize(template), null);

        Assert.Empty(Unused());
    }

    [Fact]
    public void LIB_012_a_conflict_copy_keeps_its_media_used()
    {
        Media("media/images/conflict.jpg");
        lib.With(Template());
        Directory.CreateDirectory(Path.Combine(lib.Root, "shows"));
        File.WriteAllText(
            Path.Combine(lib.Root, "shows", I<Show>(10) + " (2).json"),
            VersionedFile.Serialize(ShowUsing(10, "media/images/conflict.jpg")));

        Assert.Empty(Unused());
    }

    [Theory]
    [InlineData("shows/00000000-0000-0000-0000-000000000010.json")]
    [InlineData("templates/00000000-0000-0000-0000-000000000011.json")]
    [InlineData("services/00000000-0000-0000-0000-000000000012.json")]
    [InlineData("service-templates/00000000-0000-0000-0000-000000000013.json")]
    [InlineData("library.json")]
    public void LIB_012_an_unreadable_show_or_settings_file_or_draft_stops_the_list(string damaged)
    {
        Media("media/images/old.jpg");
        Damaged(damaged);

        var scan = Scan();

        Assert.Empty(scan.Unused);
        Assert.Equal([damaged], scan.Unreadable);
    }

    [Fact]
    public void LIB_012_an_unreadable_draft_stops_the_list()
    {
        Media("media/images/old.jpg");
        var folder = Path.Combine(localRoot, "drafts", "show");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, I<Show>(10) + ".json"), "{ damaged");
        drafts.Save(DraftKind.Service, I<Service>(5).Value, "not a service", null); // readable draft file, unreadable object

        var scan = Scan();

        Assert.Empty(scan.Unused);
        Assert.Equal([$"draft service/{I<Service>(5)}.json", $"draft show/{I<Show>(10)}.json"], scan.Unreadable);
    }

    [Fact]
    public void LIB_012_files_outside_media_are_never_listed()
    {
        Media("pictures/stray.jpg", "media/images/old.jpg");
        lib.With(Template());

        Assert.Equal(["media/images/old.jpg"], Unused());
        Assert.Equal(1, Scan().MediaCount);
    }
}
