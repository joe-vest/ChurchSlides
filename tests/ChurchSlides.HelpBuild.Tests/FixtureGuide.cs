namespace ChurchSlides.HelpBuild.Tests;

/// <summary>A temp copy of the fixture guide (<c>Fixtures/good</c> as <c>user</c>, beside <c>Fixtures/user-work</c>) that a test may change.</summary>
public sealed class FixtureGuide : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "help-tests-" + Guid.NewGuid().ToString("N"));

    public FixtureGuide()
    {
        Source = Path.Combine(root, "user");
        Output = Path.Combine(root, "help");
        CopyFolder(Path.Combine(AppContext.BaseDirectory, "Fixtures", "good"), Source);
        CopyFolder(Path.Combine(AppContext.BaseDirectory, "Fixtures", "user-work"), Path.Combine(root, "user-work"));
    }

    public string Source { get; }

    public string Output { get; }

    public BuildResult Build() => HelpBuilder.Build(Source, Output, "9.8.7");

    public string Page(string path) => File.ReadAllText(Path.Combine(Output, path));

    public void Change(string file, string from, string to)
    {
        var path = Path.Combine(Source, file);
        var text = File.ReadAllText(path).ReplaceLineEndings("\n");
        Assert.Contains(from, text);
        File.WriteAllText(path, text.Replace(from, to));
    }

    private static void CopyFolder(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }
}
