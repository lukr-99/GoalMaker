using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalMaker.App.Localization;
using GoalMaker.Core.Settings;
using Wpf.Ui.Controls;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// The categories of Settings by their ids in contracts/vectors/settings.json, in list order, with a
/// live summary each, and which one's page is open (<see cref="SettingsPageRules"/>). The view draws the
/// list and the pages; this decides what opens, where Back goes and where opening Settings lands. Also
/// the way from Areas and tags to the full Areas page.
/// </summary>
public sealed partial class SettingsCategoriesViewModel : ObservableObject
{
    public const string Account = "account";
    public const string Appearance = "appearance";
    public const string Planning = "planning";
    public const string DayDial = "day-dial";
    public const string Areas = "areas";
    public const string Claude = "claude";
    public const string QuickAdd = "quick-add";
    public const string MiniWindows = "mini-windows";
    public const string Startup = "startup";
    public const string Data = "data";
    public const string Updates = "updates";
    public const string About = "about";
    public const string Developer = "developer";

    private static readonly (string Id, string Title, SymbolRegular Icon)[] All =
    [
        (Account, "Settings.Account", SymbolRegular.Person24),
        (Appearance, "Settings.Appearance", SymbolRegular.Color24),
        (Planning, "Settings.Planning", SymbolRegular.CalendarClock24),
        (DayDial, "Settings.DayDial", SymbolRegular.DataPie24),
        (Areas, "Areas.Title", SymbolRegular.Tag24),
        (Claude, "Settings.Claude", SymbolRegular.Sparkle24),
        (QuickAdd, "Settings.QuickAdd", SymbolRegular.Flash24),
        (MiniWindows, "Settings.MiniWindows", SymbolRegular.WindowMultiple20),
        (Startup, "Settings.Startup", SymbolRegular.Power24),
        (Data, "Settings.Backup", SymbolRegular.Save24),
        (Updates, "Settings.Updates", SymbolRegular.ArrowDownload24),
        (About, "Settings.About", SymbolRegular.Info24),
        (Developer, "Settings.Developer", SymbolRegular.Code24),
    ];

    private readonly SettingsViewModel page;
    private readonly ISettingsStore settings;
    private readonly AreasViewModel areas;
    private readonly IStrings strings;
    private readonly Action openAreas;
    private string? returnTo;

    /// <summary>The category whose page shows, or null while the list does.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    private SettingsCategoryViewModel? shown;

    public SettingsCategoriesViewModel(SettingsViewModel page, ISettingsStore settings, AreasViewModel areas, IStrings strings, Action openAreas)
    {
        this.page = page;
        this.settings = settings;
        this.areas = areas;
        this.strings = strings;
        this.openAreas = openAreas;
        Categories = [.. All.Where(category => category.Id != Developer || page.IsDevBuild)
            .Select(category => new SettingsCategoryViewModel(category.Id, strings.Get(category.Title), category.Icon))];
        page.PropertyChanged += (_, _) => Refresh();
        areas.Areas.CollectionChanged += (_, _) => Refresh();
        areas.Tags.CollectionChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>Every category id in list order; Developer is only in a dev build.</summary>
    public static IReadOnlyList<string> Order { get; } = [.. All.Select(category => category.Id)];

    /// <summary>The rows of the list, for this build.</summary>
    public IReadOnlyList<SettingsCategoryViewModel> Categories { get; }

    /// <summary>
    /// The owner opened Settings: back on the page they left for a screen of its own (About), or where
    /// <see cref="SettingsPageRules.Landing"/> says.
    /// </summary>
    public void Land(bool hasProblems)
    {
        Refresh();
        OpenPage(returnTo ?? SettingsPageRules.Landing(hasProblems, page.CanInstall));
        returnTo = null;
    }

    /// <summary>The next <see cref="Land"/> comes back to this page, for Back from a screen it opened.</summary>
    public void ReturnTo(string id) => returnTo = id;

    /// <summary>Opens a category's page, or the list for null or a category this build does not have.</summary>
    public void OpenPage(string? id)
    {
        var target = SettingsPageRules.ShownPage(id, [.. Categories.Select(category => category.Id)]);
        Shown = Categories.FirstOrDefault(category => category.Id == target);
    }

    [RelayCommand]
    private void Open(SettingsCategoryViewModel category) => OpenPage(category.Id);

    private bool CanGoBack() => SettingsPageRules.BackCloses(Shown?.Id);

    /// <summary>From a page back to the list.</summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back() => Shown = null;

    [RelayCommand]
    private void OpenAreas() => openAreas();

    private void Refresh()
    {
        foreach (var category in Categories)
        {
            category.Summary = SettingsSummary.Of(category.Id, page, settings, areas.Areas.Count, areas.Tags.Count, strings);
            category.NeedsAttention = category.Id == Updates && page.CanInstall;
        }
    }
}
