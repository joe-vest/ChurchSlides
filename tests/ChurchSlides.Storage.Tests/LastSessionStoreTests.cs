using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.Storage.Tests;

/// <summary>SAFE-005: <c>last-session.json</c>, the running flag and the slide on the Output (C9.1 decision 1).</summary>
public class LastSessionStoreTests
{
    [Fact]
    public void SAFE_005_last_session_round_trips()
    {
        using var temp = new TempFolder();
        var store = new LastSessionStore(new LocalDataPaths(temp.Path));
        var session = new LastSession
        {
            Running = true,
            ServiceId = Id<Service>.New(),
            ItemId = Id<ServiceItem>.New(),
            SlideId = Id<Slide>.New(),
            Presenting = true,
        };

        Assert.Equal(SaveOutcome.Saved, store.Save(session).Outcome);

        Assert.Equal(session, store.Load());
        Assert.Equal(["last-session.json"], temp.Files());
        Assert.Contains("\"schemaVersion\": 1", File.ReadAllText(temp.Combine("last-session.json")));

        store.Save(new LastSession { Running = true });
        Assert.Equal(new LastSession { Running = true }, store.Load());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("this is { not json")]
    [InlineData("")]
    [InlineData("[1, 2, 3]")]
    [InlineData("""{ "schemaVersion": 1, "running": "yes" }""")]
    public void SAFE_005_missing_or_damaged_file_reads_as_a_clean_exit(string? content)
    {
        using var temp = new TempFolder();
        if (content is not null)
        {
            Directory.CreateDirectory(temp.Path);
            File.WriteAllText(temp.Combine("last-session.json"), content);
        }

        var loaded = new LastSessionStore(new LocalDataPaths(temp.Path)).Load();

        Assert.Equal(new LastSession(), loaded);
        Assert.False(loaded.Running);
    }
}
