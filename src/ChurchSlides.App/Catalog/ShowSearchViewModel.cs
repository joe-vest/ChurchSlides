using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Catalog;

public sealed record KindFilter(string Label, ShowKind? Kind);

public sealed record CategoryFilter(string Label, Id<Category>? Id);

public sealed record TagFilter(string Label, string? Tag);

/// <summary>
/// A Show in the results. <see cref="MatchNote"/> says why it matched when that isn't its title (CAT-004).
/// <see cref="SlideCount"/> counts every slide and <see cref="Marks"/> shows ♪ / ⚡ (C5.2e); both are empty when the
/// Show is no longer loaded.
/// </summary>
public sealed record ShowSearchRow(Id<Show> ShowId, string Title, string Kind, string Category, string? MatchNote, int? SlideCount, string Marks)
{
    /// <summary>"12 slides", "1 slide", or "" with no count.</summary>
    public string SlidesText => SlideCount switch
    {
        null => "",
        1 => "1 slide",
        var n => $"{n} slides",
    };

    /// <summary>Null with no marks, so no tooltip shows.</summary>
    public string? MarksToolTip => ShowMarks.ToolTip(Marks);
}

/// <summary>The search list's marks: ♪ when a Show has audio (AUD-008), ⚡ when it or any slide has Actions (ACT-001).</summary>
public static class ShowMarks
{
    public const string Audio = "♪";
    public const string Actions = "⚡";

    public static string For(Show show)
    {
        var audio = show.Audio is not null;
        var actions = !show.Actions.IsDefaultOrEmpty || show.Slides.Any(s => !s.Actions.IsDefaultOrEmpty);
        return (audio, actions) switch
        {
            (true, true) => $"{Audio} {Actions}",
            (true, false) => Audio,
            (false, true) => Actions,
            _ => "",
        };
    }

    public static string? ToolTip(string marks) => marks switch
    {
        Audio => "Audio",
        Actions => "Actions",
        "" => null,
        _ => "Audio and Actions",
    };
}

/// <summary>
/// The search box, Kind and Category filters and results as one piece (CAT-003, CAT-004, C2.4 decision 3). The results
/// update on every change with no delay; title matches come first, as the index ranks them. The Catalog uses it as it
/// is; the Service editor and Placeholders preset and lock the filters (CAT-006). Use on the UI thread.
/// </summary>
public sealed class ShowSearchViewModel : ObservableObject
{
    public const string NoCategory = "(no Category)";
    public const string InLyrics = "in lyrics";
    public const string CcliNumber = "CCLI number";

    private static readonly CategoryFilter AllCategories = new("All", null);
    private static readonly TagFilter AllTags = new("All", null);

    private readonly ICatalogSearch search;
    private readonly Func<IReadOnlyList<Category>> categories;
    private readonly Func<Id<Show>, Show?> findShow;
    private string text = "";
    private KindFilter kind;
    private CategoryFilter category = AllCategories;
    private IReadOnlyList<CategoryFilter> categoryFilters = [];
    private TagFilter tag = AllTags;
    private IReadOnlyList<TagFilter> tagFilters = [];
    private bool canChangeTag = true;
    private IReadOnlyList<ShowSearchRow> results = [];
    private ShowSearchRow? selected;
    private bool canChangeKind = true;
    private bool canChangeCategory = true;
    private string? fillLine;
    private (string Text, KindFilter Kind, CategoryFilter Category, TagFilter Tag, bool CanChangeKind, bool CanChangeCategory)? beforeFill;

    /// <param name="categories">The Library's Categories by name.</param>
    /// <param name="findShow">The loaded Show for a hit, for its slide count and marks (C5.2e).</param>
    public ShowSearchViewModel(ICatalogSearch search, Func<IReadOnlyList<Category>> categories, Func<Id<Show>, Show?> findShow)
    {
        this.search = search;
        this.categories = categories;
        this.findShow = findShow;
        kind = Kinds[0];
        Refresh();
    }

    public IReadOnlyList<KindFilter> Kinds { get; } = [new("All", null), new("Songs", ShowKind.Song), new("Presentations", ShowKind.Presentation)];

    public string Text
    {
        get => text;
        set
        {
            if (SetProperty(ref text, value ?? "")) Run();
        }
    }

    public KindFilter Kind
    {
        get => kind;
        set
        {
            if (canChangeKind && value is not null && SetProperty(ref kind, value)) Run();
        }
    }

    /// <summary>"All", then the Categories by name. A Show whose Category is missing appears under "All" only (decision 10).</summary>
    public IReadOnlyList<CategoryFilter> Categories
    {
        get => categoryFilters;
        private set => SetProperty(ref categoryFilters, value);
    }

    public CategoryFilter Category
    {
        get => category;
        set
        {
            if (canChangeCategory && value is not null && SetProperty(ref category, value)) Run();
        }
    }

    /// <summary>"All", then the tags in use (CAT-008, C10.2 decision 11).</summary>
    public IReadOnlyList<TagFilter> Tags
    {
        get => tagFilters;
        private set => SetProperty(ref tagFilters, value);
    }

    /// <summary>One tag at a time; "All" while a Placeholder is filled (C10.2 decision 12).</summary>
    public TagFilter Tag
    {
        get => tag;
        set
        {
            if (canChangeTag && value is not null && SetProperty(ref tag, value)) Run();
        }
    }

    /// <summary>False while a Placeholder is filled: Placeholders don't filter by tag (C10.2 decision 12).</summary>
    public bool CanChangeTag
    {
        get => canChangeTag;
        private set => SetProperty(ref canChangeTag, value);
    }

    /// <summary>False after <see cref="Lock"/> (CAT-006).</summary>
    public bool CanChangeFilters => canChangeKind && canChangeCategory;

    /// <summary>False while a Placeholder fixes the Kind (SVC-031).</summary>
    public bool CanChangeKind => canChangeKind;

    /// <summary>False while a Placeholder fixes the Category (SVC-031).</summary>
    public bool CanChangeCategory => canChangeCategory;

    /// <summary>"Fill "Opening song"" while the search picks a Show for a Placeholder (SVC-031), else null.</summary>
    public string? FillLine
    {
        get => fillLine;
        private set => SetProperty(ref fillLine, value);
    }

    public IReadOnlyList<ShowSearchRow> Results
    {
        get => results;
        private set => SetProperty(ref results, value);
    }

    public ShowSearchRow? Selected
    {
        get => selected;
        set => SetProperty(ref selected, value);
    }

    /// <summary>Presets the filters and stops them changing, for a screen that only offers some Shows (CAT-006).</summary>
    public void Lock(ShowKind? kindFilter, Id<Category>? categoryFilter)
    {
        SetFilters(kindFilter, categoryFilter);
        SetLocks(false, false);
    }

    /// <summary>
    /// Fill mode for a Placeholder (SVC-031, SVC-032, CAT-006): the text is cleared and the filters set to the
    /// Placeholder's and locked; a filter it leaves at "Any" stays changeable. <see cref="ExitFill"/> puts the search
    /// back as it was. The tag filter goes to "All" and is locked (C10.2 decision 12). Called again for another
    /// Placeholder, it keeps the first "before".
    /// </summary>
    /// <param name="categoryDeleted">The Placeholder's Category no longer exists: it counts as "Any" and the line says so.</param>
    public void EnterFill(string label, ShowKind? kindFilter, Id<Category>? categoryFilter, bool categoryDeleted)
    {
        beforeFill ??= (text, kind, category, tag, canChangeKind, canChangeCategory);
        text = "";
        OnPropertyChanged(nameof(Text));
        SetTag(AllTags);
        CanChangeTag = false;
        SetFilters(kindFilter, categoryDeleted ? null : categoryFilter);
        SetLocks(kindFilter is null, categoryFilter is null || categoryDeleted);
        FillLine = $"Fill \"{label}\"" + (categoryDeleted ? " (its Category was deleted)" : "");
    }

    /// <summary>Leaves fill mode: the earlier text and filters come back. Does nothing when not filling.</summary>
    public void ExitFill()
    {
        if (beforeFill is not { } before) return;
        beforeFill = null;
        FillLine = null;
        text = before.Text;
        OnPropertyChanged(nameof(Text));
        CanChangeTag = true;
        SetTag(Tags.FirstOrDefault(t => SameTag(t, before.Tag)) ?? AllTags);
        SetFilters(before.Kind.Kind, before.Category.Id);
        SetLocks(before.CanChangeKind, before.CanChangeCategory);
    }

    private void SetFilters(ShowKind? kindFilter, Id<Category>? categoryFilter)
    {
        kind = Kinds.First(k => k.Kind == kindFilter);
        category = Categories.FirstOrDefault(c => c.Id == categoryFilter) ?? AllCategories;
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(Category));
        Run();
    }

    private void SetLocks(bool changeKind, bool changeCategory)
    {
        canChangeKind = changeKind;
        canChangeCategory = changeCategory;
        OnPropertyChanged(nameof(CanChangeKind));
        OnPropertyChanged(nameof(CanChangeCategory));
        OnPropertyChanged(nameof(CanChangeFilters));
    }

    /// <summary>
    /// After a Library change (CAT-005): the Category and Tag filters and results again, keeping the selection. A picked
    /// tag no Show has any more falls back to "All", as a deleted Category does.
    /// </summary>
    public void Refresh()
    {
        Categories = [AllCategories, .. categories().Select(c => new CategoryFilter(c.Name, c.Id))];
        var same = Categories.FirstOrDefault(c => c.Id == category.Id) ?? AllCategories;
        if (same != category)
        {
            category = same; // a deleted or renamed Category
            OnPropertyChanged(nameof(Category));
        }
        Tags = [AllTags, .. search.Tags().Select(t => new TagFilter(t, t))];
        SetTag(Tags.FirstOrDefault(t => SameTag(t, tag)) ?? AllTags);
        Run();
    }

    private void SetTag(TagFilter value)
    {
        if (value == tag) return;
        tag = value;
        OnPropertyChanged(nameof(Tag));
    }

    private static bool SameTag(TagFilter a, TagFilter b) => ShowTags.Comparer.Equals(a.Tag, b.Tag);

    /// <summary>Selects the Show, first clearing the search and any unlocked filters when they hide it.</summary>
    public void Reveal(Id<Show> id)
    {
        if (Results.All(r => r.ShowId != id) && CanChangeFilters)
        {
            text = "";
            kind = Kinds[0];
            category = AllCategories;
            tag = AllTags;
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(Tag));
            OnPropertyChanged(nameof(Kind));
            OnPropertyChanged(nameof(Category));
            Run();
        }
        Selected = Results.FirstOrDefault(r => r.ShowId == id) ?? Selected;
    }

    /// <summary>Up and Down in the search box.</summary>
    public void MoveSelection(int step)
    {
        if (Results.Count == 0) return;
        var index = Selected is null ? -1 : Results.ToList().IndexOf(Selected);
        Selected = Results[Math.Clamp(index + step, 0, Results.Count - 1)];
    }

    private void Run()
    {
        var names = categories().ToDictionary(c => c.Id, c => c.Name);
        var keep = Selected?.ShowId;
        Results = [.. search.Search(new SearchQuery(text, kind.Kind, category.Id, tag.Tag)).Select(hit =>
        {
            var show = findShow(hit.ShowId);
            return new ShowSearchRow(
                hit.ShowId,
                hit.Title,
                hit.Kind == ShowKind.Song ? "Song" : "Presentation",
                names.GetValueOrDefault(hit.CategoryId, NoCategory),
                hit.Match switch
                {
                    SearchMatch.SlideText => InLyrics,
                    SearchMatch.CcliNumber => CcliNumber,
                    _ => null,
                },
                show?.Slides.Length,
                show is null ? "" : ShowMarks.For(show));
        })];
        Selected = Results.FirstOrDefault(r => r.ShowId == keep) ?? Results.FirstOrDefault();
    }
}
