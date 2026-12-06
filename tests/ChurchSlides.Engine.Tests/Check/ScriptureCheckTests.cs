using ChurchSlides.Domain.Model;
using ChurchSlides.Engine.Check;
using static ChurchSlides.Engine.Tests.Check.CheckFixture;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests.Check;

/// <summary>The pre-service check's Scripture lines (CHK-001, C7.2 decisions 10 and 11).</summary>
public class ScriptureCheckTests
{
    private static ScriptureItem Scripture(string reference, Show? generated = null, string label = "Sermon text") => new()
    {
        Id = I<ServiceItem>(100),
        Scripture = new ScriptureSpec { Label = label, BibleId = "esv", Reference = reference },
        Generated = generated,
    };

    private static CheckInput With(ScriptureItem item, bool bibleExists = true) =>
        Input(Service(1, Day, item)) with { BibleExists = id => bibleExists && id == "esv" };

    [Fact]
    public void CHK_001_a_Scripture_Item_whose_Bible_isnt_in_the_Library_is_reported()
    {
        var generated = Presentation(10, 1) with { Title = "Romans 8:28–39" };

        var w = Assert.Single(Run(With(Scripture("Rom 8:28-39", generated), bibleExists: false), CheckRules.ScriptureBible));

        Assert.Equal("1. Romans 8:28–39: the Bible isn't in this Library, so the slides can't be regenerated.", w.Message);
        Assert.Equal(I<ServiceItem>(100), w.ItemId);
    }

    [Fact]
    public void CHK_001_a_reference_with_no_slides_is_reported()
    {
        var w = Assert.Single(Run(With(Scripture("Rom 8:28-39")), CheckRules.ScriptureSlides));

        Assert.Equal("1. Rom 8:28-39: no slides (the reference couldn't be read).", w.Message);
    }

    [Fact]
    public void CHK_001_SCR_021_an_empty_slot_is_left_to_the_Placeholder_rule_by_its_label()
    {
        var warnings = Run(With(Scripture("", label: "Old Testament reading"), bibleExists: false));

        var w = Assert.Single(warnings);
        Assert.Equal(CheckRules.Placeholder, w.Rule);
        Assert.Equal("1. Old Testament reading: Placeholder not filled.", w.Message);
        Assert.Equal("1. Scripture: Placeholder not filled.", Assert.Single(Run(With(Scripture("", label: "")))).Message);
    }

    [Fact]
    public void CHK_001_a_generated_Scripture_Item_with_its_Bible_is_quiet()
    {
        Assert.Empty(Run(With(Scripture("Rom 8:28-39", Presentation(10, 1))), CheckRules.ScriptureBible));
        Assert.Empty(Run(With(Scripture("Rom 8:28-39", Presentation(10, 1))), CheckRules.ScriptureSlides));
    }
}
