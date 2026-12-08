using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Ccli;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Storage.Search;

namespace ChurchSlides.App.Catalog;

public sealed record KindFilter(string Label, ShowKind? Kind);

public sealed record CategoryFilter(string Label, Id<Category>? Id);

public sealed record TagFilter(string Label, string? Tag);

/// <summary>The Catalog's sort (CAT-009, C10.4 decision 8). <see cref="Search"/> is the index's ranking (CAT-004).</summary>
public enum ShowSort { Search, Title, Kind, Category, LastUsed, TimesUsed }

/// <summary>
/// A Show in the results. <see cref="MatchNote"/> says why it matched when that isn't its title (CAT-004).
/// <see cref="SlideCount"/> counts every slide and <see cref="Marks"/> shows ♪ / ⚡ (C5.2e); both are empty when the
/// Show is no longer loaded. <see cref="LastUsed"/> and <see cref="TimesUsed"/> are null for a Show never used, or
/// before the Catalog has read the usage logs (CAT-009).
/// </summary>
public sealed record ShowSearchRow(
    Id<Show> ShowId, string Title, string Kind, string Category, string? MatchNote, int? SlideCount, string Marks,
    DateOnly? LastUsed = null, int? TimesUsed = null)
{
    /// <summary>"6 Dec 2026", or "" when never used.</summary>
    public string LastUsedText => LastUsed?.ToString("d MMM yyyy", CultureInfo.CurrentCulture) ?? "";

    /// <summary>"3", "0" for a Show used only before the 12 months, or "" when never used.</summary>
    public string TimesUsedText => TimesUsed?.ToString(CultureInfo.CurrentCulture) ?? "";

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
/// is, with the usage columns and their sorting (CAT-009); the Service editor and Placeholders preset and lock the
/// filters (CAT-006). Use on the UI thread.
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
    private IReadOnlyDictionary<Id<Show>, ShowUseFigures> usage = new Dictionary<Id<Show>, ShowUseFigures>();

    /// <param name="categories">The Library's Categories by name.</param>
    /// <param name="findShow">The loaded Show for a hit, for its slide count and marks (C5.2e).</param>
    /// <param name="usageColumns">The Catalog's Last used and Times used columns and sortable headers (CAT-009).</param>
    public ShowSearchViewModel(ICatalogSearch search, Func<IReadOnlyList<Category>> categories, Func<Id<Show>, Show?> findShow, bool usageColumns = false)
    {
        this.search = search;
        this.categories = categories;
        this.findShow = findShow;
        UsageColumns = usageColumns;
        kind = Kinds[0];
        SortCommand = new RelayCommand<ShowSort>(SortBy);
        Refresh();
    }

    /// <summary>The header row with the usage columns, in the Catalog only (C10.4 decision 7).</summary>
    public bool UsageColumns { get; }

    public ShowSort Sort { get; private set; } = ShowSort.Search;

    /// <summary>Z-A, latest first, most first. Meaningless in the search order.</summary>
    public bool SortDescending { get; private set; }

    /// <summary>A header click: <see cref="SortBy"/>.</summary>
    public IRelayCommand<ShowSort> SortCommand { get; }

    public string TitleHeader => Header("Title", ShowSort.Title);
    public string KindHeader => Header("Kind", ShowSort.Kind);
    public string CategoryHeader => Header("Category", ShowSort.Category);
    public string LastUsedHeader => Header("Last used", ShowSort.LastUsed);
    public string TimesUsedHeader => Header("Times used", ShowSort.TimesUsed);

    private string Header(string label, ShowSort column) =>
        Sort != column ? label : label + (SortDescending ? " ▼" : " ▲");

    /// <summary>
    /// A header click (C10.4 decision 8): the first sorts the natural way (Title, Kind and Category A-Z, Last used
    /// latest first, Times used most first), the second reverses it, the third goes back to the search order. Another
    /// column starts at its own first click.
    /// </summary>
    public void SortBy(ShowSort column)
    {
        var natural = column is ShowSort.LastUsed or ShowSort.TimesUsed;
        if (column == ShowSort.Search || column != Sort) (Sort, SortDescending) = (column, natural);
        else if (SortDescending == natural) SortDescending = !natural;
        else Sort = ShowSort.Search;

        OnPropertyChanged(nameof(Sort));
        OnPropertyChanged(nameof(SortDescending));
        foreach (var header in (string[])[nameof(TitleHeader), nameof(KindHeader), nameof(CategoryHeader), nameof(LastUsedHeader), nameof(TimesUsedHeader)])
            OnPropertyChanged(header);
        Run();
    }

    /// <summary>The figures from the usage logs (CAT-009); a Show not in them was never used.</summary>
    public void SetUsage(IReadOnlyDictionary<Id<Show>, ShowUseFigures> figures)
    {
        usage = figures;
        Run();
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
        Results = Sorted(search.Search(new SearchQuery(text, kind.Kind, category.Id, tag.Tag)).Select(hit =>
        {
            var show = findShow(hit.ShowId);
            var used = usage.GetValueOrDefault(hit.ShowId);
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
                show is null ? "" : ShowMarks.For(show),
                used?.LastUsed,
                used?.TimesUsed);
        }));
        Selected = Results.FirstOrDefault(r => r.ShowId == keep) ?? Results.FirstOrDefault();
    }

    /// <summary>
    /// C10.4 decision 8: ties by title. For Last used and Times used, used Shows come first in either direction, then
    /// never-used Shows by title.
    /// </summary>
    private ShowSearchRow[] Sorted(IEnumerable<ShowSearchRow> hits)
    {
        var rows = hits.ToArray();
        var byTitle = StringComparer.CurrentCultureIgnoreCase;

        IOrderedEnumerable<ShowSearchRow> Ordered<TKey>(IEnumerable<ShowSearchRow> source, Func<ShowSearchRow, TKey> key, IComparer<TKey>? comparer = null) =>
            (SortDescending ? source.OrderByDescending(key, comparer) : source.OrderBy(key, comparer)).ThenBy(r => r.Title, byTitle);

        IEnumerable<ShowSearchRow> UsedFirst<TKey>(Func<ShowSearchRow, TKey> key) =>
            Ordered(rows.Where(r => r.LastUsed is not null), key)
                .Concat(rows.Where(r => r.LastUsed is null).OrderBy(r => r.Title, byTitle));

        return Sort switch
        {
            ShowSort.Title => [.. Ordered(rows, r => r.Title, byTitle)],
            ShowSort.Kind => [.. Ordered(rows, r => r.Kind, byTitle)],
            ShowSort.Category => [.. Ordered(rows, r => r.Category, byTitle)],
            ShowSort.LastUsed => [.. UsedFirst(r => r.LastUsed)],
            ShowSort.TimesUsed => [.. UsedFirst(r => r.TimesUsed)],
            _ => rows,
        };
    }
}
