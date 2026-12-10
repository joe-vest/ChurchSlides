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
            new MigrationStep<Service>(2, LabelScripture),
            new MigrationStep<ServiceTemplate>(2, LabelScripture),
            new MigrationStep<LibrarySettings>(1, _ => { }), // may now have "timers"; nothing to change
            new MigrationStep<Service>(3, _ => { }), // C10.1: references may now have "showTitle" (SVC-026)
            new MigrationStep<ServiceTemplate>(3, _ => { }),
            new MigrationStep<ServiceState>(1, data => data.Remove("logPromptDeclined")), // C10.1: CCLI-016 withdrawn
            new MigrationStep<Show>(1, _ => { }), // C10.2: slides may now have "labelColor", audio "volume" (SHOW-009, AUD-023)
            new MigrationStep<Service>(4, _ => { }), // C10.2: Show Copies and generated slides are whole Shows
            new MigrationStep<ServiceTemplate>(4, _ => { }),
            new MigrationStep<ServiceUsageLog>(1, MarkReportable), // C10.4: every Show logged (CCLI-011)
            new MigrationStep<LibrarySettings>(2, _ => { }), // C10.9: may now have "standardFonts" (SLD-021d)
        ]);
    }

    /// <summary>C10.4 decision 1: a version 1 log held only reportable Shows (CAT-009 counts just those).</summary>
    private static void MarkReportable(JsonObject data)
    {
        if (data["entries"] is not JsonArray entries) return;
        foreach (var entry in entries.OfType<JsonObject>()) entry["reportable"] = true;
    }

    /// <summary>C7.2 decision 1: each Scripture Item gains an empty label and loses its verses-per-slide setting.</summary>
    private static void LabelScripture(JsonObject data)
    {
        if (data["items"] is not JsonArray items) return;
        foreach (var item in items.OfType<JsonObject>())
        {
            if (item["$type"]?.GetValue<string>() != "scripture" || item["scripture"] is not JsonObject spec) continue;
            spec.Remove("versesPerSlide");
            spec.TryAdd("label", "");
        }
    }
}
