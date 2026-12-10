using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;

namespace ChurchSlides.Domain.Tests;

/// <summary>The Library's Standard fonts list (SLD-021d, C10.9 decisions 1, 2 and 5).</summary>
public class FontListEditingTests
{
    private static LibrarySettings Of(params string[] fonts) => new() { StandardFonts = [.. fonts] };

    [Fact]
    public void SLD_021d_LIB_004_standard_fonts_round_trip_and_are_left_out_when_empty()
    {
        var text = VersionedFile.Serialize(Of("Georgia", "Segoe UI"));
        var empty = VersionedFile.Serialize(Of());

        Assert.Equal(["Georgia", "Segoe UI"], VersionedFile.Deserialize<LibrarySettings>(text).Value!.StandardFonts.ToArray());
        Assert.Contains("\"standardFonts\"", text);
        Assert.DoesNotContain("standardFonts", empty);
        Assert.Empty(VersionedFile.Deserialize<LibrarySettings>(empty).Value!.StandardFonts.ToArray());
    }

    [Fact]
    public void SLD_021d_add_appends_a_font_trimmed()
    {
        var result = FontListEditing.Add(Of("Georgia"), "  Segoe UI ");

        Assert.True(result.Succeeded);
        Assert.Equal(["Georgia", "Segoe UI"], result.Settings.StandardFonts.ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("georgia")]
    public void SLD_021d_add_refuses_blank_and_a_font_already_listed_ignoring_case(string name)
    {
        var settings = Of("Georgia");

        var result = FontListEditing.Add(settings, name);

        Assert.False(result.Succeeded);
        Assert.Same(settings, result.Settings);
        Assert.False(string.IsNullOrWhiteSpace(result.RefusedReason));
    }

    [Fact]
    public void SLD_021d_remove_and_move_keep_the_order()
    {
        var settings = Of("Georgia", "Segoe UI", "Arial");

        Assert.Equal(["Georgia", "Arial"], FontListEditing.Remove(settings, "segoe ui").StandardFonts.ToArray());
        Assert.Equal(["Segoe UI", "Georgia", "Arial"], FontListEditing.Move(settings, "Segoe UI", up: true).StandardFonts.ToArray());
        Assert.Equal(["Georgia", "Arial", "Segoe UI"], FontListEditing.Move(settings, "Segoe UI", up: false).StandardFonts.ToArray());

        // Nothing to do: the same instance.
        Assert.Same(settings, FontListEditing.Move(settings, "Georgia", up: true));
        Assert.Same(settings, FontListEditing.Move(settings, "Arial", up: false));
        Assert.Same(settings, FontListEditing.Remove(settings, "Verdana"));
        Assert.Same(settings, FontListEditing.Move(settings, "Verdana", up: true));
    }

    [Fact]
    public void SLD_021d_font_names_match_ignoring_case() =>
        Assert.True(FontNames.Comparer.Equals("Gill Sans", "GILL SANS"));
}
