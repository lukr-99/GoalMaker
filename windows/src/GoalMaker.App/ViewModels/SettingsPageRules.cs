namespace GoalMaker.App.ViewModels;

/// <summary>
/// How Settings moves between its list of categories and a category's page, as
/// contracts/vectors/settings.json states it, shared with the phone's SettingsPageRules. The PC always
/// shows one at a time, so the vector's side by side cases are the phone's.
/// </summary>
public static class SettingsPageRules
{
    /// <summary>The category whose page shows, or null for the list; one this build does not have shows the list.</summary>
    public static string? ShownPage(string? open, IReadOnlyList<string> categories) =>
        open is not null && categories.Contains(open) ? open : null;

    /// <summary>Whether Back returns to the list; on the list it is not Settings' to handle.</summary>
    public static bool BackCloses(string? shown) => shown is not null;

    /// <summary>
    /// Where opening Settings lands: on Updates while an update waits and nothing went wrong, since that
    /// is what the mark on the Settings item stands for then; otherwise null, the list, where the problems are.
    /// </summary>
    public static string? Landing(bool hasProblems, bool hasUpdate) =>
        hasUpdate && !hasProblems ? SettingsCategoriesViewModel.Updates : null;
}
