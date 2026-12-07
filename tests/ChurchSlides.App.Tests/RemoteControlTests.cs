using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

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
