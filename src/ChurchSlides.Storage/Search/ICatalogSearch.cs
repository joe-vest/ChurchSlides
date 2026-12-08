using ChurchSlides.Domain;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.Storage.Search;

/// <summary>
/// An empty <see cref="Text"/> lists every Show. Kind, Category and Tag narrow the result (CAT-003, CAT-008); the tag
/// matches ignoring case and accents, and the text never matches tags (C10.2 decision 13).
/// </summary>
public sealed record SearchQuery(string Text, ShowKind? Kind = null, Id<Category>? CategoryId = null, string? Tag = null);

/// <summary>Best match first (CAT-004). <see cref="All"/> is the empty query.</summary>
public enum SearchMatch { All, TitleStart, Title, CcliNumber, SlideText }

public sealed record SearchHit(Id<Show> ShowId, string Title, ShowKind Kind, Id<Category> CategoryId, SearchMatch Match);

public interface ICatalogSearch
{
    IReadOnlyList<SearchHit> Search(SearchQuery query);

    /// <summary>The distinct tags of Catalog Shows, sorted ignoring case and accents (CAT-008, C10.2 decision 9).</summary>
    IReadOnlyList<string> Tags();
}
