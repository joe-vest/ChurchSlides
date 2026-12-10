using System.Collections.Immutable;
using System.Text.Json;
using ChurchSlides.Domain.Import;

namespace ChurchSlides.Storage;

/// <summary>One <c>.show</c> file: its name and the show read from it, or the problem that stopped it.</summary>
public sealed record FreeShowFile(string FileName, FreeShowShow? Show, string? Problem);

/// <summary>What <see cref="FreeShowFolder.Read"/> found: the shows by file name, and the FreeShow category names they use.</summary>
public sealed record FreeShowFolderContents(ImmutableArray<FreeShowFile> Shows, ImmutableArray<string> CategoryNames);

/// <summary>
/// A FreeShow data folder the user chose (IMP-001, C10.8 decision 1): its <c>Shows</c> subfolder when there is one, else
/// the folder itself; group and category names from <c>Config/settings_synced.json</c> when present. Slow on a big
/// folder: call it off the UI thread.
/// </summary>
public static class FreeShowFolder
{
    public const string CantBeRead = "Can't be read";

    private const string SettingsFile = "settings_synced.json";

    public static FreeShowFolderContents Read(string folder, bool keepEmphasis)
    {
        var showsFolder = Directory.Exists(Path.Combine(folder, "Shows")) ? Path.Combine(folder, "Shows") : folder;
        if (!Directory.Exists(showsFolder)) return new([], []);

        var (groups, categories) = ReadSettings(Path.GetDirectoryName(Path.GetFullPath(showsFolder)) ?? folder);
        var shows = Directory.EnumerateFiles(showsFolder, "*.show")
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(path => ReadShow(path, groups, categories, keepEmphasis))
            .ToImmutableArray();
        var names = shows.Select(s => s.Show?.CategoryName).OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToImmutableArray();
        return new(shows, names);
    }

    private static FreeShowFile ReadShow(string path, FreeShowGroups groups, IReadOnlyDictionary<string, string> categories, bool keepEmphasis)
    {
        var name = Path.GetFileName(path);
        try
        {
            return new(name, FreeShowShow.Parse(File.ReadAllText(path), groups, categories, keepEmphasis), null);
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            return new(name, null, CantBeRead);
        }
    }

    /// <summary>Global groups and category names from FreeShow's settings in <paramref name="dataFolder"/>; FreeShow's defaults when there are none.</summary>
    private static (FreeShowGroups Groups, IReadOnlyDictionary<string, string> Categories) ReadSettings(string dataFolder)
    {
        var groups = FreeShowGroups.Defaults;
        var categories = new Dictionary<string, string>(StringComparer.Ordinal);
        var path = Path.Combine(dataFolder, "Config", SettingsFile);
        if (!File.Exists(path)) return (groups, categories);

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return (groups, categories);

            foreach (var (key, value) in Entries(root, "categories"))
                if (Text(value, "name") is { Length: > 0 } name) categories[key] = name;

            foreach (var (key, value) in Entries(root, "groups"))
            {
                var isDefault = value.TryGetProperty("default", out var d) && d.ValueKind == JsonValueKind.True;
                var name = (isDefault ? FreeShowGroups.DefaultName(key) : null) ?? Text(value, "name");
                if (!string.IsNullOrWhiteSpace(name)) groups = groups.With(key, new FreeShowGroup(name.Trim(), Text(value, "color")));
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return (FreeShowGroups.Defaults, new Dictionary<string, string>());
        }
        return (groups, categories);
    }

    private static IEnumerable<(string Key, JsonElement Value)> Entries(JsonElement root, string name) =>
        root.TryGetProperty(name, out var map) && map.ValueKind == JsonValueKind.Object
            ? map.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Object).Select(p => (p.Name, p.Value))
            : [];

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
