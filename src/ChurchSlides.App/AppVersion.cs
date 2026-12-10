using System.Reflection;

namespace ChurchSlides.App;

/// <summary>
/// The version shown in the "Starting" log line and on Settings ▸ This computer (C9.3 decision 6, PLT-001):
/// "1.0.0 (3e4078d)", from the informational version the SDK stamps ("1.0.0+&lt;commit&gt;").
/// </summary>
public static class AppVersion
{
    private const int ShortHash = 7;

    public static string Current { get; } =
        Text(typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "");

    public static string Text(string informationalVersion)
    {
        var plus = informationalVersion.IndexOf('+', StringComparison.Ordinal);
        if (plus < 0)
            return informationalVersion;
        var number = informationalVersion[..plus];
        var hash = informationalVersion[(plus + 1)..];
        return hash.Length == 0 ? number : $"{number} ({hash[..Math.Min(ShortHash, hash.Length)]})";
    }
}
