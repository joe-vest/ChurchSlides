using System.Text.Json;

namespace ChurchSlides.HelpBuild.Tests;

/// <summary>The search word list the build writes for the offline search box (HLP-001, C11.1 decision 13, USER-DOCS-PLAN 6.5).</summary>
public sealed class SearchTests : IDisposable
{
    private readonly FixtureGuide guide = new();

    public void Dispose() => guide.Dispose();

    /// <summary>The weight of <paramref name="word"/> for each topic path, read from the built <c>search-data.js</c>.</summary>
    private Dictionary<string, int> Weights(string word)
    {
        var script = guide.Page(Search.DataFile);
        Assert.StartsWith(Search.DataPrefix, script);
        using var data = JsonDocument.Parse(script[Search.DataPrefix.Length..].TrimEnd().TrimEnd(';'));
        var topics = data.RootElement.GetProperty("topics").EnumerateArray().Select(t => t[0].GetString()!).ToList();
        if (!data.RootElement.GetProperty("words").TryGetProperty(word, out var hits))
            return [];
        return hits.EnumerateArray().ToDictionary(h => topics[h[0].GetInt32()], h => h[1].GetInt32());
    }

    [Fact]
    public void HLP_001_Search_data_ranks_title_over_index_over_summary_over_body()
    {
        guide.Change("help-home.md", "title: ChurchSlides Help", "title: ChurchSlides Zephyr Help");
        guide.Change("start/install.md", "index: [Install,", "index: [Install, Zephyr,");
        guide.Change("screens/home.md", "from the operator screen", "from the zephyr screen");
        guide.Change("start/first-start.md", "See [below](#steps).", "See [below](#steps) and the zephyr.");

        Assert.Empty(guide.Build().Errors);

        var zephyr = Weights("zephyr");
        Assert.Equal(4, zephyr.Count);
        Assert.True(zephyr["index"] > zephyr["start/install"]);
        Assert.True(zephyr["start/install"] > zephyr["screens/home"]);
        Assert.True(zephyr["screens/home"] > zephyr["start/first-start"]);
        Assert.Equal(Search.TitleWeight, Weights("library")["start/first-start"]); // the best field counts, not the sum
        Assert.Contains("../search-data.js", guide.Page("start/install.html"));
        Assert.Contains("../search.js", guide.Page("start/install.html"));
    }

    [Fact]
    public void HLP_001_Search_data_ignores_case_and_accents_and_matches_word_beginnings()
    {
        guide.Change("start/install.md", "Run the setup file. Press", "Run the setup file at the Café. Pre-service, press");

        guide.Build();

        Assert.Contains("start/install", Weights("cafe").Keys);
        Assert.Empty(Weights("café"));
        Assert.Contains("start/install", Weights("churchslides").Keys); // from the title "…ChurchSlides"
        // Words are split at punctuation, so the box's word-beginning match finds "pre" and "service" ("plac" → placeholder).
        Assert.Contains("start/install", Weights("pre").Keys);
        Assert.Contains("start/install", Weights("service").Keys);
        Assert.Contains("start/first-start", Weights("library").Keys); // "Library:" in the index
        Assert.Empty(Weights("the")); // common words are left out
        Assert.Equal("eglise", Search.Normalize("ÉGLISE")); // search.js normalizes what's typed the same way
    }

    [Fact]
    public void HLP_001_Search_data_includes_index_see_words()
    {
        guide.Build();

        // index-see.yml says "Playlist: Service"; first-start has the index entry Service.
        Assert.Equal(Search.IndexWeight, Weights("playlist")["start/first-start"]);
        Assert.DoesNotContain("start/install", Weights("playlist").Keys);
    }
}
