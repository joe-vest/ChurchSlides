using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Domain.Navigation;

namespace ChurchSlides.App;

/// <summary>
/// One Service Item in the operator's list (LIVE-004, LIVE-016; C2.2 decision 7): a header with its number, title,
/// Kind, status and copy note, a ♪ while its audio plays, and its slides beneath.
/// </summary>
public sealed class ServiceItemRow : ObservableObject
{
    private bool isCurrent;
    private bool isAudioPlaying;

    public ServiceItemRow(int number, ServiceItem item, SequenceItem sequence, Func<SlideRef, Task<ImageSource?>> thumbnail)
    {
        Number = number;
        ItemId = item.Id;
        CopyNote = CopyNoteFor(item);
        HasAudio = sequence.Show?.Audio is not null;
        (Title, Kind, Status) = Describe(item, sequence);
        var slides = sequence.Show?.Slides ?? [];
        var slideIds = slides.Select(x => x.Id).ToList();
        var blocked = item is ScriptureItem ? SkipRules.ScriptureReason
            : sequence.Show is { } show && !SkipRules.CanSkip(show) ? SkipRules.CuedAudioReason
            : null;
        Slides = [.. sequence.Slides.Select((s, n) =>
        {
            var slide = slides.FirstOrDefault(x => x.Id == s.SlideId);
            return new SlideRow(
                new SlideRef(item.Id, s.SlideId),
                SlideText(slide, n),
                s.IsSkipped,
                thumbnail,
                Math.Max(0, slideIds.IndexOf(s.SlideId)),
                blocked,
                slide is null ? null : SlideTitleColors.Of(slide)?.Hex);
        })];
    }

    /// <summary>
    /// An item's title, Kind and status, as the operator window and the Service editor show them (LIVE-006, SVC-026). A
    /// missing Show shows the title its item kept. An empty Scripture slot looks like a Placeholder under its label; a filled one shows its passage (C7.2 decision 10).
    /// </summary>
    public static (string Title, string Kind, string? Status) Describe(ServiceItem item, SequenceItem sequence) => (item, sequence.Status) switch
    {
        (PlaceholderItem p, _) => (p.Placeholder.Label, "", "Empty Placeholder"),
        (ScriptureItem s, SequenceItemStatus.UnfilledPlaceholder) => (s.Scripture.Label is { Length: > 0 } label ? label : "Scripture", "Scripture", "Empty Placeholder"),
        (ScriptureItem s, SequenceItemStatus.NotGenerated) => (s.Scripture.Reference, "Scripture", "Not generated"),
        (ScriptureItem s, _) => (s.Generated?.Title ?? s.Scripture.Reference, "Scripture", null),
        (_, SequenceItemStatus.MissingShow) => (item is ShowReferenceItem { ShowTitle: { Length: > 0 } title } ? title : UnknownShow, "", "Missing show"),
        _ => (sequence.Show!.Title, sequence.Show.Kind.ToString(), null),
    };

    /// <summary>A missing Show's title when its Service Item kept none (written before C10.1).</summary>
    public const string UnknownShow = "Unknown Show";

    /// <summary>A slide's title, or "Slide 3" when it has none (<paramref name="index"/> counts from 0).</summary>
    public static string SlideText(Slide? slide, int index) => slide?.Label is { Length: > 0 } label ? label : $"Slide {index + 1}";

    public int Number { get; }
    public Id<ServiceItem> ItemId { get; }
    public string Title { get; }

    /// <summary>Song, Presentation or Scripture; empty when there is no Show.</summary>
    public string Kind { get; }

    /// <summary>Missing show, Empty Placeholder or Not generated (LIVE-006); null for a playable item.</summary>
    public string? Status { get; }

    public const string ModifiedNote = "Modified for this Service";
    public const string ServiceOnlyNote = "For this Service only";

    /// <summary>
    /// A Show Copy's note: "Modified for this Service" (SVC-022), or "For this Service only" when it has no catalog
    /// original (C7.4 decision 6); null for anything else.
    /// </summary>
    public static string? CopyNoteFor(ServiceItem item) => item switch
    {
        ShowCopyItem { OriginShowId: null } => ServiceOnlyNote,
        ShowCopyItem => ModifiedNote,
        _ => null,
    };

    public string? CopyNote { get; }

    public IReadOnlyList<SlideRow> Slides { get; }

    /// <summary>Its Show has an Audio Track: the toolbar offers Play while it is current (AUD-013).</summary>
    public bool HasAudio { get; }

    /// <summary>The playing track belongs to this item: ♪ on the header (C4.1 decision 10).</summary>
    public bool IsAudioPlaying
    {
        get => isAudioPlaying;
        set => SetProperty(ref isAudioPlaying, value);
    }

    /// <summary>The current slide is in this item.</summary>
    public bool IsCurrent
    {
        get => isCurrent;
        set => SetProperty(ref isCurrent, value);
    }
}

/// <summary>One slide in the operator's list: label, thumbnail (loaded when first shown), Skipped, current, selected.</summary>
public sealed class SlideRow(SlideRef slide, string label, bool isSkipped, Func<SlideRef, Task<ImageSource?>> load, int index = 0, string? skipBlockedReason = null, string? titleColor = null) : ObservableObject
{
    private bool isCurrent;
    private bool isSelected;
    private bool loading;
    private ImageSource? thumbnail;

    public SlideRef Ref { get; } = slide;
    public Id<Slide> SlideId => Ref.SlideId;
    public string Label { get; } = label;

    /// <summary>The title's color as <c>#RRGGBB</c>; null keeps the title plain (SHOW-009).</summary>
    public string? TitleColor { get; } = titleColor;

    /// <summary>The slide's place in its Show (from 0), for opening the slide editor at it (LIVE-042).</summary>
    public int Index { get; } = index;

    /// <summary>Why Skip and Include are off for this slide: cued audio (SVC-025) or a Scripture reading (LIVE-043); null when they work.</summary>
    public string? SkipBlockedReason { get; } = skipBlockedReason;

    /// <summary>Greyed with a SKIPPED badge (LIVE-017).</summary>
    public bool IsSkipped { get; } = isSkipped;

    /// <summary>On the Output while presenting (strong highlight).</summary>
    public bool IsCurrent
    {
        get => isCurrent;
        set => SetProperty(ref isCurrent, value);
    }

    /// <summary>Selected while not presenting (outline, DEC-021).</summary>
    public bool IsSelected
    {
        get => isSelected;
        set => SetProperty(ref isSelected, value);
    }

    /// <summary>Starts loading on first read, so only the rows on screen are rendered (the list is virtualized).</summary>
    public ImageSource? Thumbnail
    {
        get
        {
            if (!loading)
            {
                loading = true;
                _ = LoadAsync();
            }
            return thumbnail;
        }
    }

    private async Task LoadAsync()
    {
        thumbnail = await load(Ref);
        OnPropertyChanged(nameof(Thumbnail));
    }
}
