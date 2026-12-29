namespace ChurchSlides.HelpBuild.Tests;

/// <summary>The writing kit files the build generates (HLP-001, C11.1 decision 14; USER-DOCS-PLAN 9.1) and the coverage report (8.4).</summary>
public sealed class KitFilesTests
{
    [Fact]
    public void HLP_001_Kit_files_are_up_to_date()
    {
        var guide = RealGuideTests.GuideFolder();
        var folder = KitFiles.KitFolder(guide);

        foreach (var (name, content) in KitFiles.Generate(guide))
        {
            var path = Path.Combine(folder, name);
            Assert.True(File.Exists(path), $"{path} is missing. {KitFiles.RegenerateHint}");
            Assert.True(content == File.ReadAllText(path).ReplaceLineEndings("\n"), $"{path} is out of date. {KitFiles.RegenerateHint}");
        }
    }

    [Fact]
    public void HLP_001_UI_labels_reads_literal_xaml_labels_per_screen()
    {
        const string main = """
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Title="ChurchSlides">
              <StackPanel>
                <Button Content="Go Live" Command="{Binding GoLiveCommand}" ToolTip="Start presenting" />
                <Button Content="{Binding PlayAudioLabel}" />
                <Label Content="_Search__all" />
                <TextBlock Text="Next&#x2026;" />
                <Button Content="Go Live" />
                <ToggleButton><ToggleButton.Style><Style><Setter Property="Content" Value="Pause" /></Style></ToggleButton.Style></ToggleButton>
              </StackPanel>
            </Window>
            """;
        const string unknown = """<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TabItem Header="Extra" /></UserControl>""";
        const string frd = """
            ## 3. Glossary and taxonomy

            | Term | Code name | Definition |
            |---|---|---|
            | Library | `Library` | The root folder. |
            | Show Kind | `ShowKind` | Song or Presentation. |

            | Screen | What it is | Title bar |
            |---|---|---|
            | Home | The main window | ChurchSlides |
            | Show Editor | Edit one Show | Show Editor: River of Grace |

            ## 4. Next
            | Not | a glossary term |
            """;

        var labels = KitFiles.UiLabels([("MainWindow", main), ("ZebraView", unknown)], frd);

        var home = Section(labels, "Home");
        Assert.Equal(["ChurchSlides", "Go Live", "Start presenting", "Search_all", "Next…", "Pause", "Play", "Restart", "Library problems", "Turn on", "Turn off", "Blank", "Show picture"], home);
        Assert.Equal(["Extra"], Section(labels, "ZebraView"));
        Assert.Contains("Choose folder...", Section(labels, "First start (Library prompt)"));
        Assert.Equal(["Library", "Show Kind"], Section(labels, "Glossary terms"));
        Assert.Equal(["Home", "Show Editor"], Section(labels, "Screen names"));
        Assert.Contains(KitFiles.RegenerateHint, labels);
    }

    private static List<string> Section(string file, string heading)
    {
        var lines = file.Split('\n');
        var start = Array.IndexOf(lines, "## " + heading);
        Assert.True(start >= 0, $"no section {heading}");
        return lines.Skip(start + 1).TakeWhile(l => !l.StartsWith("## ", StringComparison.Ordinal)).Where(l => l.StartsWith("- ", StringComparison.Ordinal)).Select(l => l[2..]).ToList();
    }

    [Fact]
    public void HLP_001_Guide_map_lists_every_topic_in_contents_order()
    {
        using var guide = new FixtureGuide();

        var map = KitFiles.Generate(guide.Source)[KitFiles.GuideMapFile];

        Assert.Contains("| `index` | home | ChurchSlides Help | What do you want to do? |", map);
        var first = map.IndexOf("| `start/first-start` | task | Choose your Library the first time | Pick the folder that holds your Shows, Services and Templates. |", StringComparison.Ordinal);
        var install = map.IndexOf("| `start/install` | task |", StringComparison.Ordinal);
        var home = map.IndexOf("| `screens/home` | screen |", StringComparison.Ordinal);
        Assert.True(first > 0 && first < install && install < home);
        Assert.Contains("## Screen reference", map);
    }

    [Fact]
    public void HLP_001_Report_lists_skeletons_and_requirements_no_topic_covers()
    {
        using var guide = new FixtureGuide();
        guide.Change("start/install.md", "Run the setup file. Press <kbd>F1</kbd> for Help. The [online copy](https://github.com/joe-vest/ChurchSlides) is there too.\n\n## Steps\n\n1. Run the setup file.\n\n## Result\n\nChurchSlides is installed.\n",
            "This page is being written.\n");
        const string traceability = """
            | ID | Priority | Status | Note |
            |---|---|---|---|
            | LIB-010 | MUST | done |  |
            | LIB-011 | SHOULD | done |  |
            | LIB-012 | MAY | done |  |
            | LIB-013 | MUST | not built |  |
            | PLT-003 | MUST | done |  |
            | PLT-004 | MUST NOT | met |  |
            """;

        var report = Coverage.Report(guide.Source, traceability);

        Assert.Contains("Skeleton topics (1): start/install", report);
        Assert.Contains("Requirements no topic covers (1): LIB-011", report);
    }
}
