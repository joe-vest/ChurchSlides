using ChurchSlides.Domain.Model;
using ChurchSlides.Storage;
using static ChurchSlides.Engine.Tests.TestLibrary;

namespace ChurchSlides.Engine.Tests;

/// <summary>Saving the Library settings from the Settings window (C2.6a; CCLI-001, CCLI-004, LIB-006, TPL-010).</summary>
public sealed class SettingsOperationsTests : IDisposable
{
    private readonly TestLibrary lib = new TestLibrary().With(Template(), Settings());
    private readonly List<LibraryChanges> changes = [];
    private readonly LoadedLibrary loaded;
    private readonly SettingsOperations settings;

    public SettingsOperationsTests()
    {
        loaded = LoadedLibrary.Load(lib.Library);
        settings = new SettingsOperations(lib.Library, loaded, changes.Add);
    }

    public void Dispose() => lib.Dispose();

    private LibrarySettings OnDisk() => lib.Library.Settings.Load().Result.Value!;

    [Fact]
    public void CCLI_001_CCLI_004_save_writes_library_json_and_the_loaded_library_takes_the_new_values()
    {
        var current = settings.Load();
        var changed = current.Settings with { CcliLicenseNumber = "1234567", CopyrightFormat = "{{show.title}} · CCLI {{church.ccliLicense}}" };

        var done = Assert.IsType<SettingsResult.Done>(settings.Save(changed, current.Stamp));

        Assert.Equal(changed, OnDisk());
        Assert.Equal(changed, loaded.Settings);
        Assert.True(lib.Library.Settings.Load().Stamp!.SameContentAs(done.Stamp));
        var change = Assert.Single(changes);
        Assert.True(change.IsOwn);
        Assert.True(change.Settings);
    }

    [Fact]
    public void LIB_006_saving_twice_with_the_stamp_from_the_first_save_works()
    {
        var current = settings.Load();
        var first = Assert.IsType<SettingsResult.Done>(settings.Save(current.Settings with { CcliLicenseNumber = "1" }, current.Stamp));

        Assert.IsType<SettingsResult.Done>(settings.Save(current.Settings with { CcliLicenseNumber = "2" }, first.Stamp));

        Assert.Equal("2", OnDisk().CcliLicenseNumber);
    }

    [Fact]
    public void LIB_006_a_file_changed_on_disk_since_load_gives_changed_elsewhere_and_is_not_overwritten()
    {
        var current = settings.Load();
        lib.Elsewhere(Settings() with { CcliLicenseNumber = "999" });

        Assert.IsType<SettingsResult.ChangedElsewhere>(settings.Save(current.Settings with { CcliLicenseNumber = "111" }, current.Stamp));

        Assert.Equal("999", OnDisk().CcliLicenseNumber);
        Assert.Null(loaded.Settings.CcliLicenseNumber);
        Assert.Empty(changes);
    }

    [Fact]
    public void LIVE_030_an_invalid_value_gives_failed_and_writes_nothing()
    {
        var current = settings.Load();

        var failed = Assert.IsType<SettingsResult.Failed>(settings.Save(current.Settings with { CrossfadeMilliseconds = 5000 }, current.Stamp));

        Assert.Contains("crossfade", failed.Message);
        Assert.Equal(300, OnDisk().CrossfadeMilliseconds);
        Assert.Empty(changes);
    }

    [Fact]
    public void LIB_006_a_library_with_no_library_json_yet_saves_one()
    {
        using var empty = new TestLibrary();
        var fresh = LoadedLibrary.Load(empty.Library);
        var operations = new SettingsOperations(empty.Library, fresh, changes.Add);
        var current = operations.Load();
        Assert.Null(current.Stamp);

        Assert.IsType<SettingsResult.Done>(operations.Save(current.Settings with { Canvas = CanvasAspect.Ratio4x3 }, current.Stamp));

        Assert.Equal(CanvasAspect.Ratio4x3, empty.Library.Settings.Load().Result.Value!.Canvas);
    }

    [Fact]
    public void TPL_010_a_saved_library_default_template_goes_into_the_template_set()
    {
        var current = settings.Load();

        settings.Save(current.Settings with { DefaultTemplateId = TemplateId }, current.Stamp);

        Assert.Equal(TemplateId, loaded.TemplateSet.LibraryDefault);
    }
}
