using System.Text.Json.Serialization;
using ChurchSlides.Engine.Remote;

namespace ChurchSlides.Remote;

/// <summary>The events' JSON, generated at build time (C8.1 decision 14).</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RemoteState))]
[JsonSerializable(typeof(RemoteOutline))]
[JsonSerializable(typeof(RemoteGoTo))]
[JsonSerializable(typeof(RemoteAppState))]
[JsonSerializable(typeof(RemoteAppSlides))]
internal sealed partial class RemoteJson : JsonSerializerContext;

/// <summary>The body of <c>POST /api/goto</c> (C8.1 decision 11). Strings, so a bad id is a 400 and not an exception.</summary>
internal sealed record RemoteGoTo(string? Item, string? Slide);

/// <summary>The answer to <c>GET /api/app/slides</c> (REM-013): the phone's outline with the revision it belongs to.</summary>
internal sealed record RemoteAppSlides(string Revision, IReadOnlyList<RemoteEntry> Items);
