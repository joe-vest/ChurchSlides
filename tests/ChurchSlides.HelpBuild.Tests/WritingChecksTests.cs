namespace ChurchSlides.HelpBuild.Tests;

/// <summary>The writing checks of USER-DOCS-PLAN 9.6 (HLP-001, C11.1 decision 15): errors fail the build, warnings don't.</summary>
public sealed class WritingChecksTests : IDisposable
{
    private readonly FixtureGuide guide = new();

    public void Dispose() => guide.Dispose();

    private void AssertError(string error)
    {
        var result = guide.Build();
        Assert.Contains(result.Errors, e => e.Contains(error, StringComparison.Ordinal));
        Assert.False(Directory.Exists(guide.Output), "nothing is written when the guide has errors");
    }

    private void AssertWarning(string warning)
    {
        var result = guide.Build();
        Assert.Empty(result.Errors);
        Assert.Contains(result.Warnings, w => w.Contains(warning, StringComparison.Ordinal));
    }

    [Fact]
    public void HLP_001_Writing_check_a_task_needs_steps_and_result()
    {
        guide.Change("start/first-start.md", "## Result\n", "## Outcome\n");

        AssertError("start/first-start.md:1: a task topic needs the heading 'Result'");
    }

    [Theory]
    [InlineData("concept", "What this means for you")]
    [InlineData("troubleshooting", "What you see")]
    [InlineData("troubleshooting", "Why it happens")]
    [InlineData("troubleshooting", "Fix")]
    public void HLP_001_Writing_check_concept_and_troubleshooting_headings(string type, string heading)
    {
        guide.Change("start/install.md", "type: task", "type: " + type);

        AssertError($"start/install.md:1: a {type} topic needs the heading '{heading}'");
    }

    [Fact]
    public void HLP_001_Writing_check_skips_structure_for_a_skeleton_topic()
    {
        var path = Path.Combine(guide.Source, "start", "first-start.md");
        var text = File.ReadAllText(path).ReplaceLineEndings("\n");
        File.WriteAllText(path, text[..(text.IndexOf("---\n", 4, StringComparison.Ordinal) + 4)] + "\nThis page is being written.\n\n## Steps\n");

        var result = guide.Build();

        Assert.Empty(result.Errors);
        Assert.DoesNotContain(result.Warnings, w => w.StartsWith("start/first-start.md", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("summary: Get ChurchSlides onto a computer.", "summary: Get ChurchSlides. Then open it.", "start/install.md:4: the summary must be one sentence")]
    [InlineData("summary: Get ChurchSlides onto a computer.", "summary: Get ChurchSlides onto a computer", "start/install.md:4: the summary must be one sentence")]
    [InlineData("summary: Get ChurchSlides onto a computer.",
        "summary: Get ChurchSlides onto a computer at church or at home, with the setup file or the zip, and then open it for the first time to try the sample.",
        "start/install.md:4: the summary has 29 words (keep it under 25)")]
    public void HLP_001_Writing_check_summary_is_one_short_sentence(string from, string to, string error)
    {
        guide.Change("start/install.md", from, to);

        AssertError(error);
    }

    [Theory]
    [InlineData("Run the setup file. Press", "Just run the setup file. Press", "start/install.md:9: 'Just' is a word to avoid")]
    [InlineData("Run the setup file. Press", "Add the item. Press", "start/install.md:9: 'item' is a word to avoid")]
    [InlineData("Run the setup file. Press", "Open the playlist. Press", "start/install.md:9: 'playlist' is a word to avoid")]
    [InlineData("title: Install, update or remove ChurchSlides", "title: Simply install ChurchSlides", "start/install.md:3: 'Simply' is a word to avoid")]
    [InlineData("Run the setup file. Press", "Pick a colour. Press", "start/install.md:9: 'colour' is a British spelling")]
    [InlineData("Run the setup file. Press", "Enter the licence. Press", "start/install.md:9: 'licence' is a British spelling")]
    [InlineData("1. Run the setup file.", "1. Run the cancelled setup file.", "start/install.md:13: 'cancelled' is a British spelling")]
    public void HLP_001_Writing_check_words_to_avoid_and_british_spellings(string from, string to, string error)
    {
        guide.Change("start/install.md", from, to);

        AssertError(error);
    }

    [Theory]
    [InlineData("Run the setup file. Press", "Run the setup file \u2014 then press", "start/install.md:9: an em dash")]
    [InlineData("Run the setup file. Press", "Run **Go Live** \u2014 then press", "start/install.md:9: an em dash")]
    [InlineData("title: Install, update or remove ChurchSlides", "title: Install \u2014 or remove", "start/install.md:3: an em dash")]
    [InlineData("summary: Get ChurchSlides onto a computer.", "summary: Get ChurchSlides \u2014 onto a computer.", "start/install.md:4: an em dash")]
    [InlineData("index: [Install, ", "index: [Install \u2014 setup, ", "start/install.md:6: an em dash")]
    public void HLP_001_Writing_check_an_em_dash_is_an_error_with_file_and_line(string from, string to, string error)
    {
        guide.Change("start/install.md", from, to);

        AssertError(error);
    }

    [Fact]
    public void HLP_001_Writing_check_an_en_dash_is_fine()
    {
        guide.Change("start/install.md", "Run the setup file. Press", "Run the setup file \u2013 then press");

        Assert.Empty(guide.Build().Errors);
    }

    [Fact]
    public void HLP_001_Writing_check_bold_must_be_a_label_glossary_term_screen_name_or_allowed()
    {
        guide.Change("start/install.md", "Run the setup file. Press", "Click **Settings ▸ Church CCLI licence**, then **Go Live** on **Home** for the **Placeholder** in the **Sample Library**. Press");
        Assert.Empty(guide.Build().Errors); // a British spelling inside a bold label is the label as shown
        Directory.Delete(guide.Output, recursive: true);

        guide.Change("start/install.md", "**Go Live**", "**Go live**");
        AssertError("start/install.md:9: **Go live** is not a label in UI-LABELS.md");
    }

    [Fact]
    public void HLP_001_Writing_check_bold_path_parts_are_each_checked()
    {
        guide.Change("start/install.md", "Run the setup file. Press", "Click **Settings ▸ Output display**. Press");

        AssertError("start/install.md:9: **Output display** is not a label in UI-LABELS.md");
    }

    [Fact]
    public void HLP_001_Writing_check_long_sentence_is_a_warning()
    {
        guide.Change("start/install.md", "Run the setup file. Press",
            "Run the setup file that you downloaded from the church website on the computer at the back of the room beside the sound desk and the projector. Press");

        AssertWarning("start/install.md:9: a sentence of 27 words (aim for under 25)");
    }

    [Fact]
    public void HLP_001_Writing_check_more_than_12_steps_is_a_warning()
    {
        guide.Change("start/install.md", "1. Run the setup file.\n", string.Concat(Enumerable.Range(1, 13).Select(i => $"{i}. Do step {i}.\n")));

        AssertWarning("start/install.md:13: 13 steps (split a task over 12 steps)");
    }

    [Fact]
    public void HLP_001_Writing_check_no_see_also_is_a_warning()
    {
        AssertWarning("start/install.md:1: no see-also");
    }
}
