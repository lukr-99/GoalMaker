using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;

namespace GoalMaker.App.ViewModels;

/// <summary>One row of the list Settings opens on: a category's icon, its title and what it is set to now.</summary>
public sealed partial class SettingsCategoryViewModel(string id, string title, SymbolRegular icon) : ObservableObject
{
    /// <summary>What the category is set to now (<see cref="SettingsSummary"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private string summary = string.Empty;

    /// <summary>Whether the row wears the accent mark, as Updates does while a new version waits.</summary>
    [ObservableProperty]
    private bool needsAttention;

    /// <summary>Its id in contracts/vectors/settings.json.</summary>
    public string Id { get; } = id;

    public string Title { get; } = title;

    public SymbolRegular Icon { get; } = icon;

    /// <summary>What a screen reader says for the row, which is one button.</summary>
    public string AccessibleName => $"{Title}, {Summary}";
}
