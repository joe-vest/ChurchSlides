using ChurchSlides.App.Editing;

namespace ChurchSlides.App.Tests.Editing;

/// <summary>Answers the editor's questions from queues and records what was asked.</summary>
internal sealed class FakePrompts : IEditorPrompts
{
    public Queue<CloseChoice> Close { get; } = new();
    public Queue<ConflictChoice> Conflicts { get; } = new();
    public Queue<bool> Drafts { get; } = new();
    public Queue<string?> Names { get; } = new();
    public Queue<string?> Images { get; } = new();
    public Queue<string?> AudioFiles { get; } = new();
    public Queue<string?> Waits { get; } = new();
    public List<string> Asked { get; } = [];
    public List<string> Errors { get; } = [];

    public CloseChoice AskSaveChanges(string title)
    {
        Asked.Add("close");
        return Close.Dequeue();
    }

    public ConflictChoice AskChangedElsewhere(string title)
    {
        Asked.Add("conflict");
        return Conflicts.Dequeue();
    }

    public bool AskRestoreDraft(string title, bool stale)
    {
        Asked.Add("draft");
        return Drafts.Dequeue();
    }

    public string? AskName(string what)
    {
        Asked.Add("name");
        return Names.Dequeue();
    }

    public string? ChooseImage()
    {
        Asked.Add("image");
        return Images.Dequeue();
    }

    public string? ChooseAudio()
    {
        Asked.Add("audio");
        return AudioFiles.Dequeue();
    }

    public string? AskAutoAdvance(string seconds)
    {
        Asked.Add("auto-advance " + seconds);
        return Waits.Dequeue();
    }

    public void ShowError(string message) => Errors.Add(message);
}
