using System.Windows.Media;

namespace GoalMaker.App.ViewModels;

/// <summary>A task on a face of the dial (docs/day-dial.md): an arc with its callout, or a row in the tray.</summary>
public sealed record DialTaskViewModel(
    string Id,
    string Title,
    int? Start,
    int Length,
    int Lane,
    int Lanes,
    Brush? Colour,
    bool IsDone,
    bool IsTop,
    bool IsOverdue,
    string TimeText,
    string LengthText,
    string AccessibleName)
{
    /// <summary>"45 min · overdue", under the title in the tray.</summary>
    public string Detail { get; init; } = string.Empty;

    public string DoneName { get; init; } = string.Empty;

    public string PlaceName { get; init; } = string.Empty;
}
