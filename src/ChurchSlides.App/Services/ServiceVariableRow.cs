using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ChurchSlides.Domain.Editing;
using ChurchSlides.Domain.Model;

namespace ChurchSlides.App.Services;

/// <summary>
/// A row of the Service editor's Variables tab (VAR-007, C3.2 decisions 4-8). The row stays the same object while its
/// name stays in the same place, so the focus survives a commit (Tab moves on while the value lands). Setting
/// <see cref="Value"/> commits it: the window binds it so that happens when the box is left.
/// </summary>
public sealed class ServiceVariableRow : ObservableObject
{
    private readonly Action<ServiceVariableRow, string> commit;
    private VariableRow row;
    private string usedIn;
    private bool isFirstUnused;
    private bool isTooLong;
    private ImageSource? thumbnail;

    internal ServiceVariableRow(VariableRow row, string usedIn, bool isFirstUnused, Action<ServiceVariableRow, string> commit)
    {
        this.row = row;
        this.usedIn = usedIn;
        this.isFirstUnused = isFirstUnused;
        this.commit = commit;
    }

    public string Name => row.Name;

    /// <summary>The value as stored, empty when the Service doesn't define it.</summary>
    public string Value
    {
        get => row.Value ?? "";
        set => commit(this, value ?? "");
    }

    /// <summary>A tall box where Enter makes a new line (VAR-010): Long text, or any value that already has a line break.</summary>
    public bool IsLongText => row.Kind == VariableKind.LongText || Value.Contains('\n', StringComparison.Ordinal);

    /// <summary>An editable drop-down: pick a choice or type (VAR-009).</summary>
    public bool HasChoices => !IsLongText && !row.Choices.IsEmpty;

    /// <summary>A one-line box: Text without choices.</summary>
    public bool IsOneLine => !IsLongText && !HasChoices;

    public IReadOnlyList<string> Choices => row.Choices;

    /// <summary>Used by a slide but empty or undefined: the amber "not filled" mark (decision 8).</summary>
    public bool IsNotFilled => row.IsUsed && !row.IsFilled;

    public bool IsUsed => row.IsUsed;

    /// <summary>Remove is offered only on rows no slide uses (decision 7).</summary>
    public bool CanRemove => !row.IsUsed;

    /// <summary>The titles of the items whose slides use it.</summary>
    public string UsedIn
    {
        get => usedIn;
        private set => SetProperty(ref usedIn, value);
    }

    /// <summary>The first row no slide uses: the "Not used by any slide" divider goes above it.</summary>
    public bool IsFirstUnused
    {
        get => isFirstUnused;
        private set => SetProperty(ref isFirstUnused, value);
    }

    /// <summary>Its value makes a slide's text overflow its box (SLD-028): the red "too long for its box" mark.</summary>
    public bool IsTooLong
    {
        get => isTooLong;
        internal set => SetProperty(ref isTooLong, value);
    }

    /// <summary>The first slide using a Long text value, so its fit shows here (decision 8).</summary>
    public ImageSource? Thumbnail
    {
        get => thumbnail;
        internal set => SetProperty(ref thumbnail, value);
    }

    internal VariableRow Row => row;

    internal void Update(VariableRow updated, string updatedUsedIn, bool firstUnused)
    {
        row = updated;
        UsedIn = updatedUsedIn;
        IsFirstUnused = firstUnused;
        foreach (var name in new[] { nameof(Value), nameof(IsLongText), nameof(HasChoices), nameof(IsOneLine), nameof(Choices), nameof(IsNotFilled), nameof(IsUsed), nameof(CanRemove) })
            OnPropertyChanged(name);
    }
}
