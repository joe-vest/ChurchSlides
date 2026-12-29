using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Time;
using ChurchSlides.Engine;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App.Tests;

/// <summary>Phone commands reach the session on the UI thread as Operator commands (C8.1 decision 13).</summary>
public class RemoteControlTests
{
    [Fact]
    public void FUT_004_remote_command_goes_through_session_as_Operator()
    {
        var session = new RecordingCommands();
        var posted = new List<Action>();
        var commands = new RemoteCommands(() => session, posted.Add);

        commands.Next();
        commands.Previous();
        commands.SetScreen(ScreenState.Logo);
        Assert.Empty(session.Calls); // nothing runs until the UI thread takes it

        posted.ForEach(a => a());
        Assert.Equal(["Next Operator", "Previous Operator", "SetScreen Logo Operator"], session.Calls);

        var none = new RemoteCommands(() => null, a => a());
        none.Next(); // no Service open: nothing happens
    }

    [Fact]
    public void REM_011_goto_calls_GoToSlide_as_Operator()
    {
        var session = new RecordingCommands();
        var posted = new List<Action>();
        var commands = new RemoteCommands(() => session, posted.Add);
        var item = Id<ServiceItem>.New();
        var slide = Id<Slide>.New();

        commands.GoToSlide(item, slide);
        Assert.Empty(session.Calls);

        posted.ForEach(a => a());
        Assert.Equal([$"GoToSlide {item} {slide} Operator"], session.Calls);
    }

    // ---- C11.4a: programs (REM-012, REM-013) ----

    [Fact]
    public void REM_013_settled_completes_after_the_commands_before_it()
    {
        var session = new RecordingCommands();
        var posted = new List<Action>();
        var commands = new RemoteCommands(() => session, posted.Add);

        commands.Next();
        var settled = commands.Settled();
        posted[0]();
        Assert.False(settled.IsCompleted);

        posted[1]();
        Assert.True(settled.IsCompletedSuccessfully);
        Assert.Equal(["Next Operator"], session.Calls);
    }

    [Fact]
    public void REM_012_a_changed_app_password_restarts_the_server()
    {
        var on = new LocalSettings { RemoteEnabled = true, RemoteToken = "token" };

        Assert.NotEqual(RemoteControl.Wanted(on), RemoteControl.Wanted(on with { RemoteAppPassword = "a" }));
        Assert.NotEqual(RemoteControl.Wanted(on with { RemoteAppPassword = "b" }), RemoteControl.Wanted(on with { RemoteAppPassword = "a" }));
        Assert.Null(RemoteControl.Wanted(on with { RemoteEnabled = false, RemoteAppPassword = "a" })); // only while the phone remote is on
    }

    [Fact]
    public void REM_013_revision_changes_with_the_Service_and_the_Library_and_not_with_Next()
    {
        var service = Service("Sunday");
        var session = new PresentationSession(service, _ => null, () => [], e => throw e, new SystemClock());
        session.StartPresenting(ServiceMode.Rehearse, CommandOrigin.Operator);
        var outline = new RemoteOutlineCache(_ => null);
        var seen = new List<string> { outline.Of(session.State).Revision };

        session.Next(CommandOrigin.Operator);
        Assert.Equal("S2", session.State.Service.Items.OfType<ShowCopyItem>().Single().LocalShow.Slides.Single(s => s.Id == session.State.Current!.Value.SlideId).Label);
        Assert.Equal(seen[0], outline.Of(session.State).Revision);

        session.Refresh(service with { Name = "Changed" });
        seen.Add(outline.Of(session.State).Revision);
        outline.Clear(); // the Library changed
        seen.Add(outline.Of(session.State).Revision);
        seen.Add(outline.Of(null).Revision); // no Service open
        seen.Add(new RemoteOutlineCache(_ => null).Of(session.State).Revision); // the app restarted

        Assert.Equal(seen.Count, seen.Distinct().Count());
        Assert.Empty(outline.Of(null).Outline.Items);
    }

    // ---- C11.4b: pictures (REM-014) ----

    [Fact]
    public async Task REM_014_a_picture_is_looked_up_on_the_UI_thread()
    {
        var posted = new List<Action>();
        var asked = new List<(SlideRef, bool)>();
        var pictures = new RemotePictures((slide, medium, _) =>
        {
            asked.Add((slide, medium));
            return Task.FromResult<byte[]?>([1]);
        }, posted.Add, (_, e) => throw e);
        var slide = new SlideRef(Id<ServiceItem>.New(), Id<Slide>.New());

        var picture = pictures.GetAsync(slide.ItemId, slide.SlideId, true, default);
        Assert.Empty(asked);
        Assert.Single(posted)();

        Assert.Equal([1], await picture);
        Assert.Equal([(slide, true)], asked);
    }

    [Fact]
    public async Task REM_014_a_failed_picture_is_logged_and_one_given_up_is_not()
    {
        var logged = new List<Exception>();
        var fault = new InvalidOperationException("render fault");
        var failing = new RemotePictures((_, _, _) => Task.FromException<byte[]?>(fault), a => a(), (_, e) => logged.Add(e));

        await Assert.ThrowsAsync<InvalidOperationException>(() => failing.GetAsync(default, default, false, default));
        Assert.Equal([fault], logged);

        using var left = new CancellationTokenSource();
        var waiting = new RemotePictures(async (_, _, cancel) =>
        {
            await Task.Delay(Timeout.Infinite, cancel);
            return null;
        }, a => a(), (_, e) => logged.Add(e)).GetAsync(default, default, false, left.Token);
        await left.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Single(logged);
    }

    private static Service Service(string name) => new()
    {
        Id = Id<Service>.New(),
        Name = name,
        Date = new DateOnly(2026, 12, 6),
        Items =
        [
            new ShowCopyItem
            {
                Id = Id<ServiceItem>.New(),
                LocalShow = new Show
                {
                    Id = Id<Show>.New(),
                    Title = "Song",
                    Kind = ShowKind.Song,
                    CategoryId = Id<Category>.New(),
                    CopyrightPlacement = CopyrightPlacement.None,
                    Slides = [new Slide { Id = Id<Slide>.New(), Label = "S1" }, new Slide { Id = Id<Slide>.New(), Label = "S2" }],
                },
            },
        ],
    };

    private sealed class RecordingCommands : ICommandApi
    {
        public List<string> Calls { get; } = [];
        public void Next(CommandOrigin origin) => Calls.Add($"Next {origin}");
        public void Previous(CommandOrigin origin) => Calls.Add($"Previous {origin}");
        public void SetScreen(ScreenState screen, CommandOrigin origin) => Calls.Add($"SetScreen {screen} {origin}");
        public void NextItem(CommandOrigin origin) => throw new NotSupportedException();
        public void PreviousItem(CommandOrigin origin) => throw new NotSupportedException();
        public void GoToSlide(SlideTarget target, CommandOrigin origin) => Calls.Add($"GoToSlide {target.ItemId} {target.SlideId} {origin}");
        public void GoToItem(Id<ServiceItem> itemId, CommandOrigin origin) => throw new NotSupportedException();
        public void ToggleScreen(ScreenState screen, CommandOrigin origin) => throw new NotSupportedException();
        public void Select(Id<ServiceItem> itemId, Id<Slide>? slideId, CommandOrigin origin) => throw new NotSupportedException();
        public void StartPresenting(ServiceMode mode, CommandOrigin origin) => throw new NotSupportedException();
        public void StopPresenting(CommandOrigin origin) => throw new NotSupportedException();
        public void StartAudio(CommandOrigin origin) => throw new NotSupportedException();
        public void StopAudio(CommandOrigin origin) => throw new NotSupportedException();
        public void RestartAudio(CommandOrigin origin) => throw new NotSupportedException();
        public void StartTimer(string name, CommandOrigin origin) => throw new NotSupportedException();
        public void StopTimer(string name, CommandOrigin origin) => throw new NotSupportedException();
    }
}
