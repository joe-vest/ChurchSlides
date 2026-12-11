using System.Collections.Immutable;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;
using ChurchSlides.Domain.Resolution;
using ChurchSlides.Storage.Watching;

namespace ChurchSlides.Engine.Check;

/// <summary>
/// One row of the pre-service check (CHK-001). There is no severity: every row is a warning (C6.2 decision 3).
/// <see cref="Rule"/> is a fixed key and <see cref="Target"/> a stable text key, so a dismissal (rule, target) survives
/// edits elsewhere (CHK-002). <see cref="ItemId"/> and <see cref="SlideId"/> say what a click opens (CHK-003).
/// </summary>
public sealed record CheckWarning(string Rule, string Target, string Message, Id<ServiceItem>? ItemId = null, Id<Slide>? SlideId = null);

/// <summary>The rule keys, in the order the rules run (C6.2 decision 4).</summary>
public static class CheckRules
{
    public const string Placeholder = "placeholder";
    public const string MissingShow = "missing-show";
    public const string ScriptureBible = "scripture-bible";
    public const string ScriptureSlides = "scripture-slides";
    public const string ScriptureReference = "scripture-reference";
    public const string Variable = "variable";
    public const string MissingMedia = "missing-media";
    public const string SongDetails = "song-details";
    public const string SongCcli = "song-ccli";
    public const string MissingFont = "missing-font";
    public const string Overflow = "overflow";
    public const string Template = "template";
    public const string ActionTarget = "action-target";
    public const string CueSlide = "cue-slide";
    public const string TimerToken = "timer-token";
    public const string ActionCycle = "action-cycle";
    public const string Library = "library";
    public const string OutputDisplay = "output-display";
}

/// <summary>One check rule: one CHK-001 bullet. Rules are independent of each other.</summary>
public interface ICheckRule
{
    IEnumerable<CheckWarning> Check(CheckContext context);
}

/// <summary>
/// What the check reads. Everything WPF or OS-bound comes in as plain values from the App (C6.2 decision 1):
/// <see cref="Overflowing"/> gives the Text Boxes of a model whose text doesn't fit (null for the copyright box,
/// SLD-028), <see cref="MediaExists"/> whether a Library media file is there, <see cref="LibraryProblems"/> the
/// monitor's list (LIB-009), <see cref="OutputFullScreen"/> whether the Output goes full screen on a second display
/// (LIVE-002) and <see cref="FontInstalled"/> whether a font family is installed on this computer (SLD-021d).
/// </summary>
public sealed record CheckInput
{
    public required Service Service { get; init; }
    public required Func<Id<Show>, Show?> FindShow { get; init; }
    public required TemplateSet Templates { get; init; }
    public required LibrarySettings Settings { get; init; }
    public Func<RenderModel, IEnumerable<Id<SlideTextBox>?>> Overflowing { get; init; } = _ => [];
    public Func<LibraryRelativePath, bool> MediaExists { get; init; } = _ => true;

    /// <summary>Whether a Scripture Item's Bible (its <c>BibleId</c> text) is in the Library.</summary>
    public Func<string, bool> BibleExists { get; init; } = _ => true;

    /// <summary>Why a Scripture Item's reference can't be read in its Bible, or null (C11.2 decision 5).</summary>
    public Func<ScriptureSpec, string?> ReferenceError { get; init; } = _ => null;
    public IReadOnlyList<LibraryProblem> LibraryProblems { get; init; } = [];
    public bool OutputFullScreen { get; init; } = true;

    /// <summary>Whether WPF can draw this font family here, matched ignoring case (C10.9 decisions 3 and 9).</summary>
    public Func<string, bool> FontInstalled { get; init; } = _ => true;

    /// <summary>The Service with the Library's Shows, Templates and settings; the App adds the rest.</summary>
    public static CheckInput For(Service service, LoadedLibrary library) => new()
    {
        Service = service,
        FindShow = library.FindShow,
        Templates = library.TemplateSet,
        Settings = library.Settings,
        BibleExists = id => Guid.TryParse(id, out var guid) && library.FindBible(new Id<Bible>(guid)) is not null,
    };
}

/// <summary>A displayable slide of the Service, resolved once for every rule (C6.2 decision 2).</summary>
public sealed record CheckedSlide(
    SlideRef Ref,
    int ItemIndex,
    Show Show,
    Slide Slide,
    int SlideIndex,
    RenderModel Model,
    ImmutableArray<Id<SlideTextBox>?> Overflowing);

/// <summary>Built once per run: the sequence, the resolved displayable slides and their overflowing boxes.</summary>
public sealed class CheckContext
{
    public CheckContext(CheckInput input)
    {
        Input = input;
        Sequence = ServiceSequence.Build(input.Service, input.FindShow);
        Slides = [.. Resolve()];
    }

    public CheckInput Input { get; }
    public Service Service => Input.Service;
    public ServiceSequence Sequence { get; }

    /// <summary>Displayable slides only, in Service order: Skipped slides aren't checked (CHK-001).</summary>
    public ImmutableArray<CheckedSlide> Slides { get; }

    /// <summary>"3. Amazing Grace": the item's position and title, never "item" (C6.2 decision 4).</summary>
    public string ItemName(int index)
    {
        var title = Sequence.Items[index].Show?.Title ?? Service.Items[index] switch
        {
            PlaceholderItem p => p.Placeholder.Label,
            ScriptureItem s when string.IsNullOrWhiteSpace(s.Scripture.Reference) => s.Scripture.Label is { Length: > 0 } label ? label : "Scripture",
            ScriptureItem s => s.Scripture.Reference,
            _ => "Missing Show",
        };
        return $"{index + 1}. {title}";
    }

    /// <summary>"3. Amazing Grace, slide 2 (Chorus)".</summary>
    public string SlideName(CheckedSlide slide) =>
        $"{ItemName(slide.ItemIndex)}, slide {slide.SlideIndex + 1}" + (slide.Slide.Label is { Length: > 0 } label ? $" ({label})" : "");

    public int ItemIndex(Id<ServiceItem> itemId)
    {
        for (var n = 0; n < Service.Items.Length; n++)
        {
            if (Service.Items[n].Id == itemId) return n;
        }

        return -1;
    }

    private IEnumerable<CheckedSlide> Resolve()
    {
        for (var n = 0; n < Sequence.Items.Length; n++)
        {
            if (Sequence.Items[n].Show is not { } show) continue;
            var item = Service.Items[n];
            for (var s = 0; s < show.Slides.Length; s++)
            {
                var slide = show.Slides[s];
                if (Sequence.Items[n].Slides[s].IsSkipped) continue;

                var model = SlideResolver.Resolve(slide, new ResolutionContext
                {
                    Templates = Input.Templates,
                    Library = Input.Settings,
                    Show = show,
                    Service = Service,
                    Position = SlidePosition.For(show, slide, item),
                });
                yield return new CheckedSlide(new SlideRef(item.Id, slide.Id), n, show, slide, s, model, [.. Input.Overflowing(model)]);
            }
        }
    }
}
