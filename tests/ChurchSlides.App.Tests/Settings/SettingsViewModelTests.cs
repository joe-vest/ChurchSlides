using ChurchSlides.App.Editing;
using ChurchSlides.App.Settings;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Serialization;
using ChurchSlides.Storage;

namespace ChurchSlides.App.Tests.Settings;

/// <summary>The Settings window's two tabs, Save and Close (C2.6b decisions 2-11).</summary>
public sealed class SettingsViewModelTests : IDisposable
{
    private readonly SettingsHarness h = new();

    private SettingsViewModel Vm => h.Vm;

    public void Dispose() => h.Dispose();

    [Fact]
    public void PLT_001_settings_this_computer_shows_the_version() => Assert.Equal(AppVersion.Current, Vm.Version);

    [Fact]
    public void CCLI_001_LIB_001_the_form_opens_with_the_current_values_and_save_is_off_until_something_changes()
    {
        Assert.Equal(CanvasAspect.Ratio16x10, Vm.Canvas);
        Assert.Equal(TransitionKind.Crossfade, Vm.Transition);
        Assert.Equal(300, Vm.CrossfadeMilliseconds);
        Assert.Equal("123456", Vm.CcliLicense);
        Assert.Equal(LibrarySettings.DefaultCopyrightFormat, Vm.CopyrightFormat);
        Assert.Equal("logo.png", Vm.LogoName);
        Assert.Equal("Plain", Vm.DefaultTemplate?.Name);
        Assert.Equal(h.LibraryFolder, Vm.LibraryFolder);
        Assert.Null(Vm.OutputDisplay?.Value);
        Assert.False(Vm.IsDirty);
        Assert.False(Vm.SaveCommand.CanExecute(null));
        Assert.Equal("Settings", Vm.Title);

        Vm.CcliLicense = "7654321";

        Assert.True(Vm.SaveCommand.CanExecute(null));
        Assert.Equal("Settings ●", Vm.Title);
        Vm.CcliLicense = "123456";
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void CCLI_001_CCLI_004_save_writes_the_library_tab_trims_the_licence_and_an_empty_licence_means_none()
    {
        Vm.CcliLicense = "  ";
        Vm.CopyrightFormat = "{{show.title}}";

        Assert.True(Vm.Save());

        Assert.Null(h.OnDisk().CcliLicenseNumber);
        Assert.Equal("{{show.title}}", h.OnDisk().CopyrightFormat);
        Assert.Equal(VersionedFile.Serialize(h.OnDisk()), VersionedFile.Serialize(h.Loaded.Settings)); // records compare their lists by reference
        Assert.False(Vm.IsDirty);

        Vm.CcliLicense = " 99 ";
        Assert.True(Vm.Save()); // the new stamp lets the form save again
        Assert.Equal("99", h.OnDisk().CcliLicenseNumber);
    }

    [Fact]
    public void CCLI_004_reset_to_default_restores_the_copyright_format()
    {
        Vm.CopyrightFormat = "x";

        Vm.ResetCopyrightCommand.Execute(null);

        Assert.Equal(LibrarySettings.DefaultCopyrightFormat, Vm.CopyrightFormat);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIVE_030_the_duration_slider_is_off_for_cut_and_cut_is_saved()
    {
        Assert.True(Vm.IsDurationEnabled);

        Vm.Transition = TransitionKind.Cut;

        Assert.False(Vm.IsDurationEnabled);
        Assert.True(Vm.Save());
        Assert.Equal(TransitionKind.Cut, h.OnDisk().Transition);
    }

    [Fact]
    public void SLD_004_Q_012_a_new_canvas_shows_the_warning_and_save_asks_first_declining_saves_nothing()
    {
        Vm.CcliLicense = "1";
        Vm.Canvas = CanvasAspect.Ratio4x3;
        Assert.Equal(SettingsViewModel.CanvasWarningText, Vm.CanvasWarning);
        h.Prompts.Confirms.Enqueue(false);

        Assert.False(Vm.Save());

        Assert.Single(h.Prompts.Asked);
        Assert.Equal(CanvasAspect.Ratio16x10, h.OnDisk().Canvas);
        Assert.Equal("123456", h.OnDisk().CcliLicenseNumber);
        Assert.True(Vm.IsDirty);
    }

    [Fact]
    public void SLD_004_a_confirmed_canvas_is_saved_and_no_show_or_template_file_changes()
    {
        var before = Directory.EnumerateFiles(h.LibraryFolder, "*.json", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith("library.json", StringComparison.Ordinal))
            .ToDictionary(f => f, File.ReadAllText);
        Vm.Canvas = CanvasAspect.Ratio16x9;
        h.Prompts.Confirms.Enqueue(true);

        Assert.True(Vm.Save());

        Assert.Equal(CanvasAspect.Ratio16x9, h.OnDisk().Canvas);
        Assert.Null(Vm.CanvasWarning);
        Assert.All(before, f => Assert.Equal(f.Value, File.ReadAllText(f.Key)));

        Vm.Canvas = CanvasAspect.Ratio16x10; // switching back asks again
        h.Prompts.Confirms.Enqueue(true);
        Assert.True(Vm.Save());
        Assert.Equal(2, h.Prompts.Asked.Count);
    }

    [Fact]
    public void LIB_003_a_chosen_logo_copies_nothing_until_save_and_discard_leaves_media_unchanged()
    {
        var media = h.MediaFiles();
        h.Prompts.Images.Enqueue(h.Picture("church.png"));

        Vm.ChooseLogoCommand.Execute(null);

        Assert.Equal("church.png", Vm.LogoName);
        Assert.Equal(Path.Combine(h.Outside, "church.png"), Vm.LogoPreviewFile);
        Assert.Equal(media, h.MediaFiles());
        h.Prompts.Close.Enqueue(CloseChoice.Discard);
        Assert.True(Vm.ConfirmClose());
        Assert.Equal(media, h.MediaFiles());
        Assert.Equal("media/images/logo.png", h.OnDisk().LogoPath?.Value);
    }

    [Fact]
    public void LIB_003_LIVE_012_save_copies_the_logo_into_the_library_and_stores_a_relative_path()
    {
        h.Prompts.Images.Enqueue(h.Picture("church.png"));
        Vm.ChooseLogoCommand.Execute(null);

        Assert.True(Vm.Save());

        Assert.Equal("media/images/church.png", h.OnDisk().LogoPath?.Value);
        Assert.True(File.Exists(Path.Combine(h.LibraryFolder, "media", "images", "church.png")));
        Assert.Equal(Path.Combine(h.LibraryFolder, "media", "images", "church.png"), Path.GetFullPath(Vm.LogoPreviewFile!));
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIB_003_choosing_a_second_logo_with_the_same_name_and_other_content_is_named_dash_2()
    {
        h.Prompts.Images.Enqueue(h.Picture("church.png", 1));
        Vm.ChooseLogoCommand.Execute(null);
        Assert.True(Vm.Save());
        Directory.CreateDirectory(Path.Combine(h.Outside, "new"));
        var other = Path.Combine(h.Outside, "new", "church.png");
        File.WriteAllBytes(other, [9, 9, 9]);
        h.Prompts.Images.Enqueue(other);
        Vm.ChooseLogoCommand.Execute(null);

        Assert.True(Vm.Save());

        Assert.Equal("media/images/church-2.png", h.OnDisk().LogoPath?.Value);
    }

    [Fact]
    public void LIVE_012_remove_clears_the_logo_and_leaves_the_file()
    {
        var media = h.MediaFiles();

        Vm.RemoveLogoCommand.Execute(null);

        Assert.Equal("None", Vm.LogoName);
        Assert.False(Vm.RemoveLogoCommand.CanExecute(null));
        Assert.True(Vm.Save());
        Assert.Null(h.OnDisk().LogoPath);
        Assert.Equal(media, h.MediaFiles());
    }

    [Fact]
    public void TPL_010_the_default_template_lists_built_in_plain_then_the_templates_by_name_and_is_saved()
    {
        Assert.Equal([SettingsViewModel.BuiltInName, "Hymns", "Plain", "Scripture", "Worship"], Vm.TemplateChoices.Select(c => c.Name));

        Vm.DefaultTemplate = Vm.TemplateChoices.Single(c => c.Name == "Hymns");
        Assert.True(Vm.Save());
        Assert.Equal(Vm.TemplateChoices.Single(c => c.Name == "Hymns").Value, h.OnDisk().DefaultTemplateId);

        Vm.DefaultTemplate = Vm.TemplateChoices[0];
        Assert.True(Vm.Save());
        Assert.Null(h.OnDisk().DefaultTemplateId);
    }

    [Fact]
    public void LIB_006_changed_elsewhere_offers_reload_and_reload_shows_the_disk_values()
    {
        _ = Vm;
        var file = h.Library.Settings.Load();
        Assert.True(new FolderLibrary(h.LibraryFolder).Settings.Save(file.Result.Value! with { CcliLicenseNumber = "999" }, file.Stamp).Succeeded);
        Vm.CcliLicense = "111";
        h.Prompts.Reloads.Enqueue(true);

        Assert.False(Vm.Save());

        Assert.Equal(["reload"], h.Prompts.Asked);
        Assert.Equal("999", h.OnDisk().CcliLicenseNumber);
        Assert.Equal("999", Vm.CcliLicense);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIB_006_changed_elsewhere_and_cancel_keeps_our_values_and_writes_nothing()
    {
        _ = Vm;
        var file = h.Library.Settings.Load();
        Assert.True(new FolderLibrary(h.LibraryFolder).Settings.Save(file.Result.Value! with { CcliLicenseNumber = "999" }, file.Stamp).Succeeded);
        Vm.CcliLicense = "111";
        h.Prompts.Reloads.Enqueue(false);

        Assert.False(Vm.Save());

        Assert.Equal("999", h.OnDisk().CcliLicenseNumber);
        Assert.Equal("111", Vm.CcliLicense);
        Assert.True(Vm.IsDirty);
    }

    [Fact]
    public void LIB_007_a_change_from_elsewhere_reloads_a_clean_form_quietly()
    {
        h.ChangedElsewhere(s => s with { CcliLicenseNumber = "555", Transition = TransitionKind.Cut });

        Assert.Equal("555", Vm.CcliLicense);
        Assert.Equal(TransitionKind.Cut, Vm.Transition);
        Assert.Null(Vm.ElsewhereNotice);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIB_007_a_change_from_elsewhere_shows_the_bar_on_a_dirty_form_and_keeps_our_values()
    {
        Vm.CopyrightFormat = "ours";

        h.ChangedElsewhere(s => s with { CcliLicenseNumber = "555" });

        Assert.Equal(SettingsViewModel.ElsewhereText, Vm.ElsewhereNotice);
        Assert.Equal("ours", Vm.CopyrightFormat);
        Assert.Equal("123456", Vm.CcliLicense);
    }

    [Fact]
    public void LIVE_001_the_display_list_names_automatic_each_display_and_the_main_one()
    {
        Assert.Equal(
            ["Automatic: the first display that isn't the main one", "Display 1 · 1920×1080 (main)", "Display 2 · 1280×800"],
            Vm.DisplayChoices.Select(c => c.Name));
    }

    [Fact]
    public void LIVE_001_a_saved_display_that_is_not_connected_is_listed_and_chosen()
    {
        Assert.Equal(SaveOutcome.Saved, h.LocalStore.Save(h.LocalStore.Load() with { OutputDisplay = @"\\.\DISPLAY3" }).Outcome);

        Assert.Equal("Display 3 (not connected)", Vm.DisplayChoices[^1].Name);
        Assert.Same(Vm.DisplayChoices[^1], Vm.OutputDisplay);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIVE_001_the_display_list_follows_a_display_change()
    {
        Assert.Equal(3, Vm.DisplayChoices.Count);
        var changed = new List<string?>();
        Vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        h.Displays.Add(new DisplayInfo(@"\\.\DISPLAY3", new PixelRect(3200, 0, 1024, 768), IsPrimary: false, RefreshHz: 60));
        Vm.OnDisplaysChanged();

        Assert.Equal("Display 3 · 1024×768", Vm.DisplayChoices[^1].Name);
        Assert.Null(Vm.OutputDisplay!.Value); // Automatic stays Automatic
        Assert.Contains(nameof(SettingsViewModel.DisplayChoices), changed);

        h.Displays.RemoveAt(2);
        Vm.OnDisplaysChanged();
        Assert.Equal(3, Vm.DisplayChoices.Count);
    }

    [Fact]
    public void LIVE_001_a_picked_display_that_goes_away_stays_picked_as_not_connected()
    {
        Vm.OutputDisplay = Vm.DisplayChoices[2]; // the projector, not saved yet

        h.Displays.Remove(SettingsHarness.Projector);
        Vm.OnDisplaysChanged();

        Assert.Equal("Display 2 (not connected)", Vm.OutputDisplay!.Name);
        Assert.Same(Vm.DisplayChoices[^1], Vm.OutputDisplay);

        h.Displays.Add(SettingsHarness.Projector);
        Vm.OnDisplaysChanged();
        Assert.Equal(["Automatic: the first display that isn't the main one", "Display 1 · 1920×1080 (main)", "Display 2 · 1280×800"], Vm.DisplayChoices.Select(c => c.Name));
        Assert.Equal("Display 2 · 1280×800", Vm.OutputDisplay!.Name);
    }

    [Fact]
    public void LIVE_001_a_display_change_keeps_the_dirty_state()
    {
        Vm.OnDisplaysChanged();
        Assert.False(Vm.IsDirty);

        Vm.OutputDisplay = Vm.DisplayChoices[2];
        h.Displays.Remove(SettingsHarness.Projector);
        Vm.OnDisplaysChanged();
        Assert.True(Vm.IsDirty);

        Assert.True(Vm.Save());
        h.Displays.Add(SettingsHarness.Projector);
        Vm.OnDisplaysChanged();
        Assert.False(Vm.IsDirty);
        Assert.Equal(SettingsHarness.Projector.DeviceName, Vm.OutputDisplay!.Value);
    }

    [Fact]
    public void LIVE_001_save_writes_the_output_display_and_moves_the_output()
    {
        Vm.OutputDisplay = Vm.DisplayChoices[1];

        Assert.True(Vm.Save());

        Assert.Equal(@"\\.\DISPLAY1", h.LocalStore.Load().OutputDisplay);
        Assert.Equal(h.LibraryFolder, h.LocalStore.Load().LibraryPath);
        Assert.Equal([@"\\.\DISPLAY1"], h.Moves);
        Assert.Empty(h.Prompts.Asked);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIB_001_LIB_010_a_new_library_folder_is_saved_and_asks_to_restart()
    {
        var other = Path.Combine(h.Outside, "Other Library");
        h.Prompts.Folders.Enqueue(other);
        Vm.ChooseFolderCommand.Execute(null);
        Assert.Equal(other, Vm.LibraryFolder);
        h.Prompts.Restarts.Enqueue(true);

        Assert.True(Vm.Save());

        Assert.Equal(other, h.LocalStore.Load().LibraryPath);
        Assert.Equal([true], h.Prompts.RestartOffers);
        Assert.Equal(1, h.Restarts);
        Assert.Empty(h.Moves);
    }

    [Fact]
    public void LIB_010_while_presenting_only_later_is_offered()
    {
        h.Presenting = true;
        h.Prompts.Folders.Enqueue(h.Outside);
        Vm.ChooseFolderCommand.Execute(null);
        h.Prompts.Restarts.Enqueue(true);

        Assert.True(Vm.Save());

        Assert.Equal(h.Outside, h.LocalStore.Load().LibraryPath);
        Assert.Equal([false], h.Prompts.RestartOffers);
        Assert.Equal(0, h.Restarts);
    }

    [Fact]
    public void LIB_010_later_saves_the_folder_without_restarting_and_cancelling_the_picker_changes_nothing()
    {
        h.Prompts.Folders.Enqueue(null);
        Vm.ChooseFolderCommand.Execute(null);
        Assert.False(Vm.IsDirty);

        h.Prompts.Folders.Enqueue(h.Outside);
        Vm.ChooseFolderCommand.Execute(null);
        h.Prompts.Restarts.Enqueue(false);
        Assert.True(Vm.Save());

        Assert.Equal(0, h.Restarts);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void LIB_006_close_with_changes_asks_and_save_saves_and_cancel_keeps_the_window()
    {
        Vm.CcliLicense = "42";
        h.Prompts.Close.Enqueue(CloseChoice.Cancel);
        Assert.False(Vm.ConfirmClose());

        h.Prompts.Close.Enqueue(CloseChoice.Save);
        Assert.True(Vm.ConfirmClose());

        Assert.Equal("42", h.OnDisk().CcliLicenseNumber);
        Assert.True(Vm.ConfirmClose()); // clean: no question
        Assert.Equal(["close", "close"], h.Prompts.Asked);
    }

    // ---- The Variables tab (VAR-009, C3.2 decision 3) ----

    [Fact]
    public void VAR_009_the_variables_tab_lists_the_library_names_with_kind_and_choices()
    {
        Assert.Equal(["catechismAnswer", "catechismQuestion", "preacher"], Vm.VariableNames);
        Assert.Equal("catechismAnswer", Vm.SelectedVariable);
        Assert.Equal(VariableKind.LongText, Vm.SelectedKind);
        Assert.False(Vm.HasChoices);

        Vm.SelectedVariable = "preacher";

        Assert.Equal(VariableKind.Text, Vm.SelectedKind);
        Assert.True(Vm.HasChoices);
        Assert.Equal("Pastor Sam" + Environment.NewLine + "Pastor Lee", Vm.SelectedChoices);
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void VAR_009_add_sets_kind_and_cleaned_choices_and_save_writes_library_json()
    {
        h.Prompts.VariableNames.Enqueue(" speaker ");
        Vm.AddVariableCommand.Execute(null);

        Assert.Equal("speaker", Vm.SelectedVariable);
        Assert.True(Vm.IsDirty);
        Vm.SelectedChoices = " Elder Jo \r\n\r\nPastor Sam\nelder jo\n";
        Assert.Equal("Elder Jo" + Environment.NewLine + "Pastor Sam", Vm.SelectedChoices);

        Assert.True(Vm.Save());

        var speaker = h.OnDisk().Variables.Single(d => d.Name == "speaker");
        Assert.Equal(VariableKind.Text, speaker.Kind);
        Assert.Equal(["Elder Jo", "Pastor Sam"], speaker.Choices.ToArray());
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void VAR_009_long_text_drops_the_choices_and_going_back_is_still_dirty_until_saved()
    {
        Vm.SelectedVariable = "preacher";

        Vm.SelectedKind = VariableKind.LongText;

        Assert.False(Vm.HasChoices);
        Assert.Equal("", Vm.SelectedChoices);
        Assert.True(Vm.IsDirty);
        Vm.SelectedKind = VariableKind.Text;
        Assert.True(Vm.IsDirty); // the choices are gone
        Vm.SelectedChoices = "Pastor Sam\nPastor Lee";
        Assert.False(Vm.IsDirty); // the list compares by value
    }

    [Fact]
    public void VAR_009_remove_drops_the_name_and_selects_a_neighbour()
    {
        Vm.SelectedVariable = "catechismQuestion";

        Vm.RemoveVariableCommand.Execute(null);

        Assert.Equal(["catechismAnswer", "preacher"], Vm.VariableNames);
        Assert.Equal("preacher", Vm.SelectedVariable);
        Assert.True(Vm.Save());
        Assert.DoesNotContain(h.OnDisk().Variables, d => d.Name == "catechismQuestion");
    }

    [Theory]
    [InlineData("two words")]
    [InlineData("PREACHER")]
    public void VAR_001_VAR_009_a_refused_name_shows_the_error_and_changes_nothing(string name)
    {
        h.Prompts.VariableNames.Enqueue(name);

        Vm.AddVariableCommand.Execute(null);

        Assert.Single(h.Prompts.Errors);
        Assert.Equal(3, Vm.VariableNames.Count);
        Assert.False(Vm.IsDirty);
    }
    // ---- CCLI report (CCLI-020, C6.1 decision 5) ----

    private static ServiceUsageLog UsageLog(int service, DateOnly date, string number, string title) => new()
    {
        ServiceId = new Id<Service>(Guid.Parse($"00000000-0000-0000-0000-{service:D12}")),
        ServiceName = $"Service {service}",
        ServiceDate = date,
        LoggedAt = DateTimeOffset.UnixEpoch,
        Entries = [new UsageLogEntry { ShowId = new Id<Show>(Guid.NewGuid()), Title = title, Authors = "Writer", CcliSongNumber = number, Reportable = true }],
    };

    [Fact]
    public void CCLI_020_the_report_range_defaults_to_this_year_up_to_today()
    {
        Assert.Equal(new DateTime(2026, 1, 1), Vm.CcliReport.From);
        Assert.Equal(new DateTime(2026, 12, 6), Vm.CcliReport.To);
        Assert.Equal("CCLI report 2026-01-01 to 2026-12-06.csv", Vm.CcliReport.DefaultFileName);
        Assert.True(Vm.CcliReport.ExportCommand.CanExecute(null));
        Assert.False(Vm.IsDirty); // the report isn't a setting

        Vm.CcliReport.From = new DateTime(2026, 12, 7);
        Assert.False(Vm.CcliReport.ExportCommand.CanExecute(null));
        Assert.False(Vm.IsDirty);
    }

    [Fact]
    public void CCLI_020_export_writes_the_file_the_save_dialog_chose()
    {
        Assert.True(h.Library.UsageLogs.Save(UsageLog(1, new DateOnly(2026, 3, 1), "111", "Morning Light")).Succeeded);
        Assert.True(h.Library.UsageLogs.Save(UsageLog(2, new DateOnly(2025, 12, 28), "222", "Last Year")).Succeeded);
        Directory.CreateDirectory(h.Library.Layout.UsageLogFolder);
        File.WriteAllText(Path.Combine(h.Library.Layout.UsageLogFolder, "broken.json"), "{");
        var path = Path.Combine(h.Outside, "report.csv");
        h.Prompts.CsvFiles.Enqueue(path);

        Vm.CcliReport.ExportCommand.Execute(null);

        Assert.Equal(["CCLI report 2026-01-01 to 2026-12-06.csv"], h.Prompts.CsvNames);
        var bytes = File.ReadAllBytes(path);
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        Assert.Equal("CCLI Song Number,Title,Authors,Uses\r\n111,Morning Light,Writer,1\r\n", System.Text.Encoding.UTF8.GetString(bytes[3..]));
        Assert.Contains("broken.json", Assert.Single(h.Log), StringComparison.Ordinal);
        Assert.Empty(h.Prompts.Errors);
    }

    [Fact]
    public void CCLI_020_a_cancelled_save_dialog_writes_nothing()
    {
        h.Prompts.CsvFiles.Enqueue(null);

        Vm.CcliReport.ExportCommand.Execute(null);

        Assert.Empty(Directory.GetFiles(h.Outside));
        Assert.Empty(h.Prompts.Errors);
    }

    [Fact]
    public void LIB_012_clean_up_is_greyed_while_the_library_settings_are_unsaved()
    {
        var opened = 0;
        Vm.CleanUpMediaRequested += () => opened++;
        Assert.True(Vm.CleanUpMediaCommand.CanExecute(null));
        Assert.Null(Vm.CleanUpMediaTip);

        h.Prompts.Images.Enqueue(h.Picture("cross.png"));
        Vm.ChooseLogoCommand.Execute(null);

        Assert.False(Vm.CleanUpMediaCommand.CanExecute(null));
        Assert.Equal("Save the settings first", Vm.CleanUpMediaTip);

        Assert.True(Vm.Save());

        Assert.True(Vm.CleanUpMediaCommand.CanExecute(null));
        Vm.CleanUpMediaCommand.Execute(null);
        Assert.Equal(1, opened);
    }
}
