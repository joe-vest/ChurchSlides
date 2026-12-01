using System.Text.Json.Serialization;
using System.Collections.Immutable;

namespace ChurchSlides.Domain.Model;

/// <summary>A reusable layout: a background and named boxes with default formatting (TPL-001).</summary>
public sealed record Template
{
    [JsonRequired] public Id<Template> Id { get; init; }
    [JsonRequired] public string Name { get; init; } = "";
    [JsonRequired] public Background Background { get; init; } = new();
    [JsonRequired] public ImmutableArray<TemplateBox> Boxes { get; init; } = [];

    /// <summary>Pictures on every slide that uses this Template, below the slide's own (SLD-033).</summary>
    [JsonIgnore] public ImmutableArray<SlidePictureBox> PictureBoxes { get; init; } = [];

    /// <summary>Written only when there are pictures, so files without them don't change (C3.1M decision 3).</summary>
    [JsonInclude, JsonPropertyName("pictureBoxes")]
    internal ImmutableArray<SlidePictureBox>? PictureBoxesInFile
    {
        get => PictureBoxes.IsDefaultOrEmpty ? null : PictureBoxes;
        init => PictureBoxes = value ?? [];
    }
}

public sealed record TemplateBox
{
    [JsonRequired] public string Name { get; init; } = "";
    [JsonRequired] public RectRelative Geometry { get; init; } = null!;
    [JsonRequired] public TextDefaults Defaults { get; init; } = new();

    /// <summary>The box that receives the copyright notice (CCLI-004).</summary>
    [JsonRequired] public bool IsCopyrightBox { get; init; }
}
