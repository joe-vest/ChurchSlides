using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Engine;
using ChurchSlides.Engine.Remote;
using ChurchSlides.Remote;
using ChurchSlides.Storage.Local;

namespace ChurchSlides.App;

public enum RemoteRunState { Off, Starting, Running, PortInUse, Failed }

/// <summary>Whether the phone remote runs, for the Settings status line and the 📱 Remote button (C8.1 decisions 7 and 9).</summary>
public sealed record RemoteStatus(RemoteRunState State, int Port = 0, IPAddress? Address = null)
{
    public static RemoteStatus Off { get; } = new(RemoteRunState.Off);

    public string Text => State switch
    {
        RemoteRunState.Starting => "Starting…",
        RemoteRunState.Running when Address is null => string.Create(CultureInfo.InvariantCulture, $"Running on port {Port}. No network found."),
        RemoteRunState.Running => string.Create(CultureInfo.InvariantCulture, $"Running: http://{Address}:{Port}"),
        RemoteRunState.PortInUse => string.Create(CultureInfo.InvariantCulture, $"Port {Port} is in use by another program. Choose another port."),
        RemoteRunState.Failed => "The phone remote couldn't start. The log has the details.",
        _ => "Off",
    };
}

/// <summary>Starts and stops the phone remote (C8.1 decision 7). The Settings window and the Home toolbar read it.</summary>
public interface IRemoteSwitch
{
    RemoteStatus Status { get; }

    /// <summary>The address and token for the QR code, or null while the remote isn't running (C8.1 decision 9).</summary>
    string? PhoneUrl { get; }

    /// <summary>Raised on the UI thread.</summary>
    event Action? StatusChanged;

    /// <summary>Starts, stops or restarts the remote to match saved settings. Nothing happens when they already match.</summary>
    void Apply(LocalSettings settings);
}

/// <summary>
/// A phone's or program's command, run on the UI thread on the open session as an Operator command (C8.1 decision 13, FUT-004),
/// so a change of Show stops audio as a click would (DEC-020). With no session it does nothing.
/// </summary>
internal sealed class RemoteCommands(Func<ICommandApi?> session, Action<Action> post) : IRemoteCommands
{
    public void Next() => post(() => session()?.Next(CommandOrigin.Operator));

    public void Previous() => post(() => session()?.Previous(CommandOrigin.Operator));

    /// <summary>Posted behind the commands at the same priority, so it completes once they have run (C11.4 decision 10).</summary>
    public Task Settled()
    {
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        post(settled.SetResult);
        return settled.Task;
    }

    public void SetScreen(ScreenState screen) => post(() => session()?.SetScreen(screen, CommandOrigin.Operator));

    public void GoToSlide(Id<ServiceItem> item, Id<Slide> slide) => post(() => session()?.GoToSlide(new SlideTarget(slide, item), CommandOrigin.Operator));
}

/// <summary>
/// A program's picture of a slide (REM-014): <paramref name="picture"/> starts on the UI thread, where the slides are looked
/// up, and draws on the render thread. A failure is logged here and answered as a 500 (C11.4 decision 19).
/// </summary>
internal sealed class RemotePictures(Func<SlideRef, bool, CancellationToken, Task<byte[]?>> picture, Action<Action> post, Action<string, Exception> logError) : IRemotePictures
{
    public async Task<byte[]?> GetAsync(Id<ServiceItem> item, Id<Slide> slide, bool medium, CancellationToken cancel)
    {
        var started = new TaskCompletionSource<Task<byte[]?>>(TaskCreationOptions.RunContinuationsAsynchronously);
        post(() => started.SetResult(picture(new SlideRef(item, slide), medium, cancel)));
        try
        {
            return await (await started.Task.ConfigureAwait(false)).ConfigureAwait(false);
        }
        catch (Exception e) when (!cancel.IsCancellationRequested)
        {
            logError("Slide picture failed", e);
            throw;
        }
    }
}

/// <summary>
/// The Slides screen's outline (C8.1 decision 12), built again only when the Service or its sequence changes, or the
/// Library does: a slide change keeps both, so Next doesn't rebuild every card's text. Each build has a new revision, which
/// tells programs to get slides and pictures again (C11.4 decision 13); its first part differs in every run of the app.
/// </summary>
internal sealed class RemoteOutlineCache(Func<SlideRef, RenderModel?> modelFor)
{
    private readonly string run = Guid.NewGuid().ToString("N")[..8];
    private int builds;
    private (Service?, ServiceSequence?, RemoteOutline Outline, string Revision)? last;

    /// <summary>The Library changed, so slides may have, even where their text is the same.</summary>
    public void Clear() => last = null;

    public (RemoteOutline Outline, string Revision) Of(PresentationState? state)
    {
        if (last is var (service, sequence, built, revision) && ReferenceEquals(service, state?.Service) && ReferenceEquals(sequence, state?.Sequence))
            return (built, revision);
        built = RemoteView.Outline(state, modelFor, (item, entry) => ServiceItemRow.Describe(item, entry).Title);
        revision = string.Create(CultureInfo.InvariantCulture, $"{run}-{++builds}");
        last = (state?.Service, state?.Sequence, built, revision);
        return (built, revision);
    }
}

/// <summary>
/// The phone remote in the app (C8.1 decisions 7, 13 and 14): one <see cref="RemoteHost"/> while it is on, fed a fresh
/// <see cref="RemoteState"/> after each state or Library change. ASP.NET loads only when the remote first starts: the
/// host is held as an object and touched only in methods that aren't inlined. Use on the UI thread.
/// </summary>
public sealed class RemoteControl : IRemoteSwitch, IDisposable
{
    private readonly Composition composition;
    private readonly FileLog log;
    private readonly Dispatcher dispatcher;
    private readonly RemoteOutlineCache outline;
    private (int Port, string Token, string? AppPassword)? wanted;
    private object? host;
    private Task work = Task.CompletedTask;
    private PresentationSession? session;

    public RemoteControl(Composition composition, FileLog log)
    {
        this.composition = composition;
        this.log = log;
        dispatcher = Dispatcher.CurrentDispatcher;
        outline = new RemoteOutlineCache(composition.ModelFor);
        composition.SessionOpened += Attach;
        composition.LibraryChanged += OnLibraryChanged;
        if (composition.Session is { } open)
            Attach(open);
    }

    public RemoteStatus Status { get; private set; } = RemoteStatus.Off;

    public string? PhoneUrl => Status.State == RemoteRunState.Running && wanted is { } w && RemoteAccess.LocalAddress() is { } address
        ? string.Create(CultureInfo.InvariantCulture, $"http://{address}:{w.Port}/?t={w.Token}")
        : null;

    public event Action? StatusChanged;

    public void Apply(LocalSettings settings)
    {
        var next = Wanted(settings);
        if (next == wanted)
            return;
        wanted = next;
        var previous = work;
        work = Switch(previous, next);
    }

    /// <summary>What the host is started with, null for off. Any difference restarts it (C11.4 decision 6).</summary>
    internal static (int Port, string Token, string? AppPassword)? Wanted(LocalSettings settings) =>
        settings is { RemoteEnabled: true, RemoteToken: { } token } ? (settings.RemotePort, token, settings.RemoteAppPassword) : null;

    public void Dispose()
    {
        composition.SessionOpened -= Attach;
        composition.LibraryChanged -= OnLibraryChanged;
        Attach(null);
        wanted = null;
        if (host is not null)
            Task.Run(StopHost).Wait(TimeSpan.FromSeconds(3)); // off the UI thread: Kestrel's stop must not wait for it
    }

    /// <summary>Runs after the previous switch, so a quick off-on-off ends in the last state asked for.</summary>
    private async Task Switch(Task previous, (int Port, string Token, string? AppPassword)? next)
    {
        await previous;
        await StopHost();
        if (next is not { } w || wanted != next)
        {
            SetStatus(RemoteStatus.Off);
            return;
        }

        SetStatus(new RemoteStatus(RemoteRunState.Starting, w.Port));
        try
        {
            var started = await StartHost(w.Port, w.Token, w.AppPassword);
            SetStatus(started ? new RemoteStatus(RemoteRunState.Running, w.Port, RemoteAccess.LocalAddress()) : new RemoteStatus(RemoteRunState.PortInUse, w.Port));
            if (started)
                log.Write(string.Create(CultureInfo.InvariantCulture, $"Phone remote on port {w.Port}"));
        }
        catch (Exception e)
        {
            log.Error("Phone remote failed to start", e);
            SetStatus(new RemoteStatus(RemoteRunState.Failed, w.Port));
        }
    }

    private void SetStatus(RemoteStatus status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }

    private void Attach(PresentationSession? next)
    {
        if (session is not null)
            session.StateChanged -= OnState;
        session = next;
        if (session is not null)
            session.StateChanged += OnState;
        Publish();
    }

    private void OnState(PresentationState _) => Publish();

    private void OnLibraryChanged(LibraryChanges _)
    {
        outline.Clear();
        Publish();
    }

    private void Publish()
    {
        if (host is null)
            return;
        var state = composition.Session?.State;
        var (slides, revision) = outline.Of(state);
        PublishTo(RemoteView.State(state, composition.ModelFor), slides, RemoteView.AppState(state, revision, composition.ModelFor));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void PublishTo(RemoteState state, RemoteOutline slides, RemoteAppState appState) => ((RemoteHost)host!).Publish(state, slides, appState);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private async Task<bool> StartHost(int port, string token, string? appPassword)
    {
        var commands = new RemoteCommands(() => composition.Session, action => dispatcher.BeginInvoke(action));
        var pictures = new RemotePictures(composition.PictureAsync, action => dispatcher.BeginInvoke(DispatcherPriority.Background, action), log.Error); // behind the operator's input
        var started = new RemoteHost(commands, pictures, token, appPassword, port);
        if (!await started.StartAsync())
            return false;
        host = started;
        Publish();
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private async Task StopHost()
    {
        if (host is not RemoteHost running)
            return;
        host = null;
        await running.DisposeAsync();
    }
}
