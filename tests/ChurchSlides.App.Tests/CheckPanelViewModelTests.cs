using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Check;
using ChurchSlides.Storage;
using ChurchSlides.Storage.Samples;

namespace ChurchSlides.App.Tests;

/// <summary>The pre-service check panel on Home (C6.2b), over the sample Library in a temp folder.</summary>
public sealed class CheckPanelViewModelTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "churchslides-check-" + Guid.NewGuid().ToString("N"));
    private readonly FolderLibrary library;
    private readonly LoadedLibrary loaded;
    private CheckInput input;

    public CheckPanelViewModelTests()
    {
        library = new FolderLibrary(root);
        Assert.Empty(SampleLibrary.Write(library));
        loaded = LoadedLibrary.Load(library);
        // The sample's three deliberate gaps (Placeholder, missing Show, audio file) plus the display (LIVE-002), and,
        // until C7.2b generates them on create, the Scripture reading's slides.
        input = CheckInput.For(loaded.FindService(SampleLibrary.ServiceId)!, loaded) with
        {
            MediaExists = path => File.Exists(path.ResolveUnder(root)),
            OutputFullScreen = false,
        };
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    private CheckPanelViewModel Panel(IServiceStateRepository? states = null) =>
        new(() => input, new CheckDismissals(states ?? library.ServiceStates, _ => { }), e => throw e);

    private sealed class FailingStates(IServiceStateRepository inner) : IServiceStateRepository
    {
        public ServiceStateLoad Load(Id<Service> serviceId) => inner.Load(serviceId);
        public SaveResult Save(ServiceState state) => new(SaveOutcome.IoFailed, Error: "disk full");
        public SaveResult Delete(Id<Service> serviceId) => inner.Delete(serviceId);
    }

    [Fact]
    public void CHK_001_running_lists_the_warnings_and_counts_them_in_the_header()
    {
        var panel = Panel();

        panel.Run();

        Assert.Equal(
            [CheckRules.Placeholder, CheckRules.MissingShow, CheckRules.ScriptureSlides, CheckRules.MissingMedia, CheckRules.OutputDisplay],
            panel.Rows.Select(r => r.Warning.Rule));
        Assert.Equal("Check: 5 warnings", panel.Header);
        Assert.False(panel.HasDismissed);
    }

    [Fact]
    public void CHK_001_a_clean_check_says_so()
    {
        input = input with { Service = input.Service with { Items = [], Actions = [] }, OutputFullScreen = true };
        var panel = Panel();

        panel.Run();

        Assert.Empty(panel.Rows);
        Assert.Equal("Check: no warnings", panel.Header);
    }

    [Fact]
    public void CHK_002_dismiss_hides_the_row_counts_it_and_survives_a_restart()
    {
        var panel = Panel();
        panel.Run();
        var placeholder = panel.Rows[0];

        panel.DismissCommand.Execute(placeholder);

        Assert.Equal(4, panel.Rows.Count);
        Assert.DoesNotContain(panel.Rows, r => r.Warning == placeholder.Warning);
        Assert.Equal("Check: 4 warnings", panel.Header);
        Assert.True(panel.HasDismissed);
        Assert.Equal("1 dismissed", panel.DismissedText);

        var restarted = Panel();
        restarted.Run();
        Assert.Equal(4, restarted.Rows.Count);
        Assert.Equal("1 dismissed", restarted.DismissedText);
    }

    [Fact]
    public void CHK_002_Show_again_brings_every_dismissed_row_back()
    {
        var panel = Panel();
        panel.Run();
        panel.DismissCommand.Execute(panel.Rows[0]);
        panel.DismissCommand.Execute(panel.Rows[0]);

        panel.ShowAgainCommand.Execute(null);

        Assert.Equal(5, panel.Rows.Count);
        Assert.False(panel.HasDismissed);
        Assert.Empty(library.ServiceStates.Load(SampleLibrary.ServiceId).State.Dismissals);
    }

    [Fact]
    public void CHK_002_a_failed_save_keeps_the_row_hidden_for_this_run()
    {
        var panel = Panel(new FailingStates(library.ServiceStates));
        panel.Run();
        var first = panel.Rows[0];

        panel.DismissCommand.Execute(first);
        panel.CheckAgainCommand.Execute(null);

        Assert.DoesNotContain(panel.Rows, r => r.Warning == first.Warning);
        Assert.Equal("1 dismissed", panel.DismissedText);
    }

    [Fact]
    public void CHK_002_Check_again_runs_the_check_again()
    {
        var panel = Panel();
        panel.Run();

        input = input with { OutputFullScreen = true };
        panel.CheckAgainCommand.Execute(null);

        Assert.DoesNotContain(panel.Rows, r => r.Warning.Rule == CheckRules.OutputDisplay);
        Assert.Equal(4, panel.Rows.Count);
    }

    [Fact]
    public void CHK_003_rows_with_an_item_or_slide_open_it_and_library_and_display_rows_have_no_click()
    {
        input = input with { Overflowing = model => model.TextBoxes.Take(1).Select(b => b.SourceId) };
        var panel = Panel();
        panel.Run();
        var opened = new List<CheckWarning>();
        panel.OpenRequested += opened.Add;

        var slide = panel.Rows.First(r => r.Warning.Rule == CheckRules.Overflow);
        var item = panel.Rows.First(r => r.Warning.Rule == CheckRules.Placeholder);
        var display = panel.Rows.Single(r => r.Warning.Rule == CheckRules.OutputDisplay);
        panel.OpenCommand.Execute(slide);
        panel.OpenCommand.Execute(item);

        Assert.Equal([slide.Warning, item.Warning], opened);
        Assert.True(slide.CanOpen);
        Assert.False(display.CanOpen);
        Assert.False(panel.OpenCommand.CanExecute(display));
    }

    [Fact]
    public void CHK_001_a_check_that_fails_is_reported_and_leaves_no_rows()
    {
        Exception? reported = null;
        var panel = new CheckPanelViewModel(() => throw new InvalidOperationException("boom"),
            new CheckDismissals(library.ServiceStates, _ => { }), e => reported = e);

        panel.Run();

        Assert.IsType<InvalidOperationException>(reported);
        Assert.Empty(panel.Rows);
    }
}
