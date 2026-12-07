using System.Text.Json.Serialization;
using ChurchSlides.Engine.Remote;

namespace ChurchSlides.Remote;

/// <summary>The events' JSON, generated at build time (C8.1 decision 14).</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RemoteState))]
internal sealed partial class RemoteJson : JsonSerializerContext;
