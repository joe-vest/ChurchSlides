using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

public class ItemRulesTests
{
    [Fact]
    public void CHK_001_an_unfilled_Placeholder_is_reported_by_position_and_label()
    {
        var placeholder = new PlaceholderItem { Id = I<ServiceItem>(101), Placeholder = new PlaceholderSpec { Label = "Closing song" } };
        var input = Input(Service(1, Day, Ref(100, 10), placeholder), Song(10, 1));

        var w = Assert.Single(Run(input, CheckRules.Placeholder));

        Assert.Equal("2. Closing song: Placeholder not filled.", w.Message);
        Assert.Equal(I<ServiceItem>(101), w.ItemId);
        Assert.Equal(I<ServiceItem>(101).ToString(), w.Target);
    }

    [Fact]
    public void SVC_026_check_without_a_title_says_missing_show()
    {
        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10))), CheckRules.MissingShow));

        Assert.Equal("1. Missing show.", w.Message);
        Assert.Equal(I<ServiceItem>(100), w.ItemId);
    }

    [Fact]
    public void SVC_026_check_says_missing_show_with_its_title()
    {
        var input = Input(Service(1, Day, Ref(100, 10), Ref(101, 11) with { ShowTitle = "Amazing Grace" }), Song(10, 1));

        var w = Assert.Single(Run(input, CheckRules.MissingShow));

        Assert.Equal("2. Missing show: Amazing Grace.", w.Message);
        Assert.Equal(I<ServiceItem>(101), w.ItemId);
    }

    [Fact]
    public void CHK_001_a_Song_with_no_CCLI_number_is_reported()
    {
        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), Show(10, 1)), CheckRules.SongCcli));

        Assert.Equal("1. Show 10: no CCLI number, and not marked public domain.", w.Message);
    }

    [Fact]
    public void CHK_001_a_public_domain_Song_is_not_reported()
    {
        var song = Show(10, 1) with { Metadata = new SongMetadata { IsPublicDomain = true } };

        var warnings = Run(Input(Service(1, Day, Ref(100, 10)), song));

        Assert.DoesNotContain(warnings, w => w.Rule is CheckRules.SongCcli or CheckRules.SongDetails);
    }

    [Fact]
    public void CHK_001_a_Presentation_is_not_reported()
    {
        var warnings = Run(Input(Service(1, Day, Ref(100, 10)), Presentation(10, 1)));

        Assert.DoesNotContain(warnings, w => w.Rule is CheckRules.SongCcli or CheckRules.SongDetails);
    }

    [Theory]
    [InlineData(null, "Someone", "copyright")]
    [InlineData("2020", " ", "authors")]
    [InlineData(null, null, "copyright and authors")]
    public void CHK_001_a_Song_missing_copyright_or_authors_is_reported(string? copyright, string? authors, string missing)
    {
        var song = Song(10, 1);
        song = song with { Metadata = song.Metadata! with { Copyright = copyright, Authors = authors } };

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.SongDetails));

        Assert.Equal($"1. Show 10: {missing} missing.", w.Message);
    }

    [Fact]
    public void CHK_001_a_Show_Copy_is_checked_with_its_own_details()
    {
        var copy = new ShowCopyItem { Id = I<ServiceItem>(100), LocalShow = Show(10, 1) };

        Assert.Single(Run(Input(Service(1, Day, copy)), CheckRules.SongCcli));
    }

    [Fact]
    public void CHK_001_a_Cue_on_a_deleted_slide_is_reported()
    {
        var song = Song(10, 1, 2) with
        {
            Audio = new AudioTrack
            {
                MediaPath = LibraryRelativePath.Create("media/audio/song.mp3"),
                Cues = [new Cue(I<Slide>(1), TimeSpan.Zero), new Cue(I<Slide>(9), TimeSpan.FromSeconds(5))],
            },
        };

        var w = Assert.Single(Run(Input(Service(1, Day, Ref(100, 10)), song), CheckRules.CueSlide));

        Assert.Equal("1. Show 10: an audio Cue points at a slide that was deleted.", w.Message);
        Assert.Equal(I<ServiceItem>(100), w.ItemId);
    }
}
