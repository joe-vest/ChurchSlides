using System.Text.Json.Serialization;
using System.Collections.Immutable;

namespace ChurchSlides.Domain.Model;

/// <summary>A flat label. Each Show has exactly one (CAT-002). May carry a default Template (TPL-012).</summary>
public sealed record Category
{
    [JsonRequired] public Id<Category> Id { get; init; }
    [JsonRequired] public string Name { get; init; } = "";
    public Id<Template>? DefaultTemplateId { get; init; }
}

/// <summary>The contents of categories.json.</summary>
public sealed record CategoryList
{
    [JsonRequired] public ImmutableArray<Category> Categories { get; init; } = [];
}

public enum CanvasAspect { Ratio16x10, Ratio16x9, Ratio4x3 }

public enum TransitionKind { Cut, Crossfade }

/// <summary>Library-wide settings that sync between machines (library.json). Machine-local settings live elsewhere (LIB-008).</summary>
public sealed record LibrarySettings
{
    public const string DefaultCopyrightFormat =
        "{{show.title}} — {{show.authors}} · © {{show.copyright}} · Used by permission · CCLI License #{{church.ccliLicense}}";

    [JsonRequired] public CanvasAspect Canvas { get; init; } = CanvasAspect.Ratio16x10;
    public string? CcliLicenseNumber { get; init; }
    public LibraryRelativePath? LogoPath { get; init; }
    [JsonRequired] public TransitionKind Transition { get; init; } = TransitionKind.Crossfade;
    [JsonRequired] public int CrossfadeMilliseconds { get; init; } = 300;
    [JsonRequired] public string CopyrightFormat { get; init; } = DefaultCopyrightFormat;
    public Id<Template>? DefaultTemplateId { get; init; }
    public DateOnly? CcliReportingPeriodStart { get; init; }
    public DateOnly? CcliReportingPeriodEnd { get; init; }

    /// <summary>
    /// The Library list of Variable names with their kind and choices (VAR-009). Never values: those are per Service
    /// (DEC-009, VAR-008).
    /// </summary>
    [JsonIgnore] public ImmutableArray<VariableDefinition> Variables { get; init; } = [];

    /// <summary>Written only when the list has names, so library.json files without it don't change (C3.2 decision 2).</summary>
    [JsonInclude, JsonPropertyName("variables")]
    internal ImmutableArray<VariableDefinition>? VariablesInFile
    {
        get => Variables.IsDefaultOrEmpty ? null : Variables;
        init => Variables = value ?? [];
    }

    /// <summary>The Library's Timers (TMR-001, C5.1c decision 1): every Service can show and start any of them.</summary>
    [JsonIgnore] public ImmutableArray<CountdownTimer> Timers { get; init; } = [];

    /// <summary>Written only when there are some, like <see cref="Variables"/>.</summary>
    [JsonInclude, JsonPropertyName("timers")]
    internal ImmutableArray<CountdownTimer>? TimersInFile
    {
        get => Timers.IsDefaultOrEmpty ? null : Timers;
        init => Timers = value ?? [];
    }

    /// <summary>
    /// The Standard fonts (SLD-021d, C10.9 decision 1): family names, in the order the font menus list them first. Fonts are
    /// installed per computer, so each one marks the names it doesn't have.
    /// </summary>
    [JsonIgnore] public ImmutableArray<string> StandardFonts { get; init; } = [];

    /// <summary>Written only when there are some, like <see cref="Variables"/>.</summary>
    [JsonInclude, JsonPropertyName("standardFonts")]
    internal ImmutableArray<string>? StandardFontsInFile
    {
        get => StandardFonts.IsDefaultOrEmpty ? null : StandardFonts;
        init => StandardFonts = value ?? [];
    }
}

/// <summary>How a Variable's value is filled in a Service (VAR-009, VAR-010).</summary>
public enum VariableKind { Text, LongText }

/// <summary>
/// One name on the Library Variable list (VAR-009): its kind and, for Text, the choices its drop-down offers. A token
/// whose name isn't on the list is Text with no choices.
/// </summary>
public sealed record VariableDefinition
{
    [JsonRequired] public string Name { get; init; } = "";
    [JsonRequired] public VariableKind Kind { get; init; }

    /// <summary>Only for <see cref="VariableKind.Text"/>; written only when there are some.</summary>
    [JsonIgnore] public ImmutableArray<string> Choices { get; init; } = [];

    [JsonInclude, JsonPropertyName("choices")]
    internal ImmutableArray<string>? ChoicesInFile
    {
        get => Choices.IsDefaultOrEmpty ? null : Choices;
        init => Choices = value ?? [];
    }
}
