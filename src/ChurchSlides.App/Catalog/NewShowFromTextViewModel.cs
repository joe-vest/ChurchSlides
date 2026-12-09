using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChurchSlides.Domain;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;
using ChurchSlides.Engine;

namespace ChurchSlides.App.Catalog;

/// <summary>One preview row: the slide's number, its title in its automatic color, and its lines (C10.7 decision 9).</summary>
public sealed record NewShowFromTextRow(int Number, string Label, string? TitleColor, string Text)
{
    public const string NoText = "(no text)";
}

/// <summary>
/// The New Show from text dialog (IMP-003, C10.7 decisions 9-10): the pasted words, a text preview that follows them,
/// Title (filled from a SongSelect title line until the operator types in it), Kind and Category. Create hands itself
/// to <c>create</c>, which saves, reveals and opens the Show; the dialog closes when that worked.
/// </summary>
public sealed class NewShowFromTextViewModel : ObservableObject
{
    private readonly Func<NewShowFromTextViewModel, bool> create;
    private bool titleTyped;
    private bool settingTitle;

    private string text = "";
    private string title = "";
    private bool isSong = true;
    private Category? category;

    public NewShowFromTextViewModel(IReadOnlyList<Category> categories, Id<Category> preset, Func<NewShowFromTextViewModel, bool> create)
    {
        this.create = create;
        Categories = categories;
        category = categories.FirstOrDefault(c => c.Id == preset) ?? categories.FirstOrDefault();
        CreateCommand = new RelayCommand(Create, () => CanCreate);
    }

    public IReadOnlyList<Category> Categories { get; }

    public string Text
    {
        get => text;
        set
        {
            if (SetProperty(ref text, value)) Reparse();
        }
    }

    public string Title
    {
        get => title;
        set
        {
            if (!SetProperty(ref title, value)) return;
            if (!settingTitle) titleTyped = value.Length > 0;
            Changed();
        }
    }

    public bool IsSong
    {
        get => isSong;
        set
        {
            if (!SetProperty(ref isSong, value)) return;
            OnPropertyChanged(nameof(IsPresentation));
            OnPropertyChanged(nameof(Kind));
        }
    }

    public bool IsPresentation
    {
        get => !isSong;
        set => IsSong = !value;
    }

    public Category? Category
    {
        get => category;
        set
        {
            if (SetProperty(ref category, value)) Changed();
        }
    }

    public ShowText Parsed { get; private set; } = ShowText.Empty;

    public ObservableCollection<NewShowFromTextRow> Slides { get; } = [];

    public string SlideCount => Parsed.Slides.Length == 1 ? "1 slide" : $"{Parsed.Slides.Length} slides";

    public ShowKind Kind => IsSong ? ShowKind.Song : ShowKind.Presentation;

    /// <summary>Why Create is greyed (its tooltip), or null.</summary>
    public string? CreateReason =>
        Parsed.Slides.IsEmpty ? CatalogOperations.NoSlidesReason
        : string.IsNullOrWhiteSpace(Title) ? CatalogOperations.EmptyTitleReason
        : null;

    public bool CanCreate => CreateReason is null && Category is not null;

    public IRelayCommand CreateCommand { get; }

    /// <summary>Raised when Create worked: the window closes.</summary>
    public event Action? Created;

    private void Reparse()
    {
        Parsed = ShowText.Parse(text);
        Slides.Clear();
        for (var i = 0; i < Parsed.Slides.Length; i++)
        {
            var slide = Parsed.Slides[i];
            Slides.Add(new NewShowFromTextRow(
                i + 1,
                slide.Label,
                SlideTitleColors.Automatic(slide.Label)?.Hex,
                slide.Lines.IsEmpty ? NewShowFromTextRow.NoText : string.Join("\n", slide.Lines)));
        }

        if (!titleTyped) SetTitle(Parsed.Title ?? "");
        OnPropertyChanged(nameof(SlideCount));
        Changed();
    }

    private void SetTitle(string value)
    {
        settingTitle = true;
        try { Title = value; }
        finally { settingTitle = false; }
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(CreateReason));
        OnPropertyChanged(nameof(CanCreate));
        CreateCommand.NotifyCanExecuteChanged();
    }

    private void Create()
    {
        if (CanCreate && create(this)) Created?.Invoke();
    }
}
