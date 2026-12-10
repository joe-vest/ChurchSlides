using ChurchSlides.App.Settings;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>
/// Settings ▸ Library ▸ Standard fonts (SLD-021d, C10.9 decisions 4 and 5). This computer has Arial, Georgia and Segoe UI
/// (<see cref="SettingsHarness.InstalledFontNames"/>); the sample Library lists no standard fonts.
/// </summary>
public sealed class SettingsFontsViewModelTests : IDisposable
{
    private readonly SettingsHarness h = new();

    public void Dispose() => h.Dispose();

    private SettingsFontsViewModel Fonts => h.Vm.Fonts;

    private void Listed(params string[] fonts) => h.ChangedElsewhere(s => s with { StandardFonts = [.. fonts] });

    [Fact]
    public void SLD_021d_settings_lists_standard_fonts_and_marks_missing_ones()
    {
        Listed("Georgia", "Gill Sans");

        Assert.Equal(["Georgia", "Gill Sans"], Fonts.Rows.Select(r => r.Name));
        Assert.Equal(["Georgia", "Gill Sans (not installed on this computer)"], Fonts.Rows.Select(r => r.Display));
        Assert.Equal([true, false], Fonts.Rows.Select(r => r.IsInstalled));
        Assert.False(h.Vm.IsDirty);
    }

    [Fact]
    public void SLD_021d_a_font_installed_under_another_case_is_installed()
    {
        Listed("georgia");

        Assert.True(Assert.Single(Fonts.Rows).IsInstalled);
    }

    [Fact]
    public void SLD_021d_add_offers_installed_fonts_not_on_the_list()
    {
        Listed("GEORGIA", "Gill Sans");

        Assert.Equal(["Arial", "Segoe UI"], Fonts.Choices);
        Assert.False(Fonts.AddCommand.CanExecute(null));

        Fonts.ChoiceToAdd = "Segoe UI";
        Fonts.AddCommand.Execute(null);

        Assert.Equal(["GEORGIA", "Gill Sans", "Segoe UI"], Fonts.Rows.Select(r => r.Name));
        Assert.Equal(["Arial"], Fonts.Choices);
        Assert.Equal("Segoe UI", Fonts.SelectedFont);
        Assert.Null(Fonts.ChoiceToAdd);
    }

    [Fact]
    public void SLD_021d_move_and_remove_act_on_the_selected_font()
    {
        Listed("Arial", "Georgia", "Gill Sans");
        Assert.False(Fonts.RemoveCommand.CanExecute(null));

        Fonts.SelectedFont = "Georgia";
        Assert.True(Fonts.MoveUpCommand.CanExecute(null));
        Fonts.MoveUpCommand.Execute(null);
        Assert.Equal(["Georgia", "Arial", "Gill Sans"], Fonts.Rows.Select(r => r.Name));
        Assert.Equal("Georgia", Fonts.SelectedFont);
        Assert.False(Fonts.MoveUpCommand.CanExecute(null));

        Fonts.SelectedFont = "Gill Sans";
        Assert.False(Fonts.MoveDownCommand.CanExecute(null));
        Fonts.RemoveCommand.Execute(null);

        Assert.Equal(["Georgia", "Arial"], Fonts.Rows.Select(r => r.Name));
        Assert.Equal("Arial", Fonts.SelectedFont); // the row now in its place, or the last one
        Assert.DoesNotContain("Gill Sans", Fonts.Choices); // only installed fonts can be added
    }

    [Fact]
    public void SLD_021d_add_remove_move_mark_the_form_unsaved_and_save_writes_the_list()
    {
        Fonts.ChoiceToAdd = "Georgia";
        Fonts.AddCommand.Execute(null);
        Fonts.ChoiceToAdd = "Arial";
        Fonts.AddCommand.Execute(null);
        Fonts.MoveUpCommand.Execute(null);

        Assert.True(h.Vm.IsDirty);
        Assert.Equal("Settings ●", h.Vm.Title);
        Assert.False(h.Vm.CleanUpMediaCommand.CanExecute(null)); // C10.6 decision 6
        Assert.Empty(h.OnDisk().StandardFonts.ToArray());

        Assert.True(h.Vm.Save());

        Assert.Equal(["Arial", "Georgia"], h.OnDisk().StandardFonts.ToArray());
        Assert.Equal(["Arial", "Georgia"], h.Loaded.Settings.StandardFonts.ToArray());
        Assert.False(h.Vm.IsDirty);
    }

    [Fact]
    public void SLD_021d_putting_the_list_back_as_it_was_is_not_a_change()
    {
        Listed("Arial", "Georgia");

        Fonts.SelectedFont = "Georgia";
        Fonts.MoveUpCommand.Execute(null);
        Assert.True(h.Vm.IsDirty);
        Fonts.MoveDownCommand.Execute(null);

        Assert.False(h.Vm.IsDirty);
    }
}
