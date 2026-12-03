using System.Text.Json.Nodes;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Storage.Migration;

/// <summary>The app's migration steps (LIB-004), one per file kind and version.</summary>
public static class LibraryMigrations
{
    /// <param name="onDroppedTimer">
    /// Told the name of each Timer a version 1 Service or Service Template had: C5.1c moved Timers to library.json and
    /// doesn't copy them there (decision 2), so the app logs the ones the Library list lacks.
    /// </param>
    public static MigrationChain Create(Action<string>? onDroppedTimer = null)
    {
        void DropTimers(JsonObject data)
        {
            if (data["timers"] is JsonArray timers)
                foreach (var name in timers.Select(t => t?["name"]?.GetValue<string>()).OfType<string>())
                    onDroppedTimer?.Invoke(name);
            data.Remove("timers");
        }

        return new MigrationChain(
        [
            new MigrationStep<Service>(1, DropTimers),
            new MigrationStep<ServiceTemplate>(1, DropTimers),
            new MigrationStep<LibrarySettings>(1, _ => { }), // may now have "timers"; nothing to change
        ]);
    }
}
