using System.Text.Json;
using ChurchSlides.Domain.Text;

namespace ChurchSlides.Domain.Serialization;

/// <summary>
/// A <see cref="RichText"/> on its own as JSON, in the same shape as inside a Show file. The editor puts copies on
/// the clipboard this way (C2.3), and it gives a value comparison (records compare their arrays by reference).
/// </summary>
public static class RichTextJson
{
    public static string Serialize(RichText text) => JsonSerializer.Serialize(text, ChurchSlidesJsonContext.Default.RichText);

    /// <summary>The text, or null when the JSON isn't a readable RichText.</summary>
    public static RichText? Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, ChurchSlidesJsonContext.Default.RichText);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
