using System.Globalization;
using GoalMaker.App.Localization;
using GoalMaker.Core.Settings;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// The line under each category in Settings: what it is set to now, in the phone's words where the
/// phone has the category too. The account's address stays on its own page.
/// </summary>
public static class SettingsSummary
{
    public static string Of(string category, SettingsViewModel page, ISettingsStore settings, int areas, int tags, IStrings strings) => category switch
    {
        SettingsCategoriesViewModel.Account => strings.Get(page.IsLocalOnly ? "Settings.Summary.Local" : "Settings.Summary.SignedIn"),
        SettingsCategoriesViewModel.Appearance => strings.Get($"Settings.Summary.Theme{settings.Appearance.Mode}", page.SelectedTheme?.AccessibleName ?? string.Empty),
        SettingsCategoriesViewModel.Planning => settings.PlanTomorrowReminder is { } at
            ? strings.Get("Settings.Summary.PlanningOn", page.SelectedDayStart?.Text ?? string.Empty, at.ToString("t", CultureInfo.CurrentCulture))
            : strings.Get("Settings.Summary.PlanningOff", page.SelectedDayStart?.Text ?? string.Empty),
        SettingsCategoriesViewModel.DayDial => strings.Get("Settings.Summary.DayDial", page.DialWakeText, page.DialBedText, settings.Dial.Snap),
        SettingsCategoriesViewModel.Areas => strings.Get("Settings.Summary.Areas", Count("Area", areas, strings), Count("Tag", tags, strings)),
        SettingsCategoriesViewModel.Claude => strings.Get("Settings.Summary.Claude"),
        SettingsCategoriesViewModel.QuickAdd => page.IsQuickAddHotkeyTaken
            ? strings.Get("Settings.Summary.QuickAddTaken", page.QuickAddHotkeyText)
            : page.QuickAddHotkeyText,
        SettingsCategoriesViewModel.MiniWindows => strings.Get("Settings.Summary.MiniWindows"),
        SettingsCategoriesViewModel.Startup => strings.Get(page.StartsWithWindows ? "Settings.Summary.StartupOn" : "Settings.Summary.StartupOff"),
        SettingsCategoriesViewModel.Data => strings.Get(page.HasWeeklyBackup ? "Settings.Summary.DataWeeklyOn" : "Settings.Summary.DataWeeklyOff"),
        SettingsCategoriesViewModel.Updates => page.AvailableUpdate is { } update
            ? strings.Get("Settings.Summary.UpdateReady", update.Manifest.Version)
            : strings.Get("Settings.Summary.Version", page.VersionValue),
        SettingsCategoriesViewModel.About => strings.Get("Settings.Summary.About"),
        SettingsCategoriesViewModel.Developer => strings.Get("Settings.Summary.Developer"),
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Not a Settings category."),
    };

    private static string Count(string what, int count, IStrings strings) =>
        count == 1 ? strings.Get($"Settings.Summary.One{what}") : strings.Get($"Settings.Summary.{what}Count", count);
}
