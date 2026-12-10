namespace ChurchSlides.App.Tests;

/// <summary>The version text (C9.3 decision 6) for the log and Settings ▸ This computer.</summary>
public sealed class AppVersionTests
{
    [Fact]
    public void PLT_001_version_text_is_number_and_short_hash() =>
        Assert.Equal("0.9.0 (3e4078d)", AppVersion.Text("0.9.0+3e4078d9a1b2c3d4e5f60718293a4b5c6d7e8f90"));

    [Fact]
    public void PLT_001_version_text_without_a_hash_is_the_number_alone()
    {
        Assert.Equal("0.9.0", AppVersion.Text("0.9.0"));
        Assert.Equal("0.9.0", AppVersion.Text("0.9.0+"));
    }

    [Fact]
    public void PLT_001_the_app_carries_the_version_number() => Assert.StartsWith("1.1.0", AppVersion.Current, StringComparison.Ordinal);
}
