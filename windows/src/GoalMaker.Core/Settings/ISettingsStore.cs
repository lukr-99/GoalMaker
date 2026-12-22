using GoalMaker.Core.Backend;
using GoalMaker.Core.Planning;

namespace GoalMaker.Core.Settings;

/// <summary>
/// Device-local settings that are not synced: the appearance, when the planning day starts, quiet
/// hours, the evening reminder, the sidebar and, in dev builds, a backend override.
/// </summary>
public interface ISettingsStore
{
    Appearance Appearance { get; set; }

    /// <summary>The hour the planning day starts (docs/lists.md), 0 to 6; 4 unless changed.</summary>
    int DayStartHour { get; set; }

    /// <summary>The window that holds ordinary reminders back (docs/reminders.md); off unless set.</summary>
    QuietHours QuietHours { get; set; }

    /// <summary>When the evening Plan tomorrow reminder rings (docs/reminders.md); 20:00 unless changed, null when off.</summary>
    TimeOnly? PlanTomorrowReminder { get; set; }

    /// <summary>When the weekly review reminder rings and on which weekday (1 Monday to 7 Sunday); null when off.</summary>
    TimeOnly? WeeklyReviewReminder { get; set; }

    int WeeklyReviewWeekday { get; set; }

    /// <summary>When the monthly review reminder rings, on the first day of a month; null when off.</summary>
    TimeOnly? MonthlyReviewReminder { get; set; }

    /// <summary>When the toast for wants that became ready rings (docs/wants.md); 10:00 unless changed, null when off.</summary>
    TimeOnly? WantsReadyReminder { get; set; }

    /// <summary>How often the why reminder shows a life goal (docs/life-goals.md); weekly unless changed.</summary>
    WhyFrequency WhyReminder { get; set; }

    /// <summary>When this device last looked at its reminders, so each one is shown once (docs/reminders.md).</summary>
    DateTimeOffset? RemindedUntil { get; set; }

    /// <summary>When the owner last signed in on this PC, which starts its week (docs/sign-in.md).</summary>
    DateTimeOffset? SignedInAt { get; set; }

    /// <summary>The global quick-add shortcut as text (<c>Win+Alt+Space</c>); null for the default, empty for none.</summary>
    string? QuickAddHotkey { get; set; }

    /// <summary>Whether the composer adds tasks or chats (M7); the last choice on this PC, quick-add unless changed.</summary>
    ComposerMode ComposerMode { get; set; }

    /// <summary>Whether the sidebar is collapsed to icons.</summary>
    bool NavigationCollapsed { get; set; }

    /// <summary>
    /// The places pinned to the top of the sidebar (ADR 0014), in order, read back through
    /// <c>PlaceRules.Stored</c>: a place that no longer exists is gone and nothing left means the defaults.
    /// </summary>
    IReadOnlyList<string> PinnedPlaces { get; set; }

    /// <summary>The board columns folded to a narrow strip, the same on every project's board (docs/projects.md).</summary>
    IReadOnlyList<string> FoldedBoardColumns { get; set; }

    /// <summary>The projects pinned to the top of the Projects page's list on this PC, by id, in order (docs/projects.md).</summary>
    IReadOnlyList<string> PinnedProjects { get; set; }

    /// <summary>The projects last opened on this PC, by id, the latest first, which a quick search offers first.</summary>
    IReadOnlyList<string> RecentProjects { get; set; }

    /// <summary>The Projects page's searches run last on this PC, the latest first (docs/projects.md, "Searching items").</summary>
    IReadOnlyList<string> RecentSearches { get; set; }

    /// <summary>How the Goals page shows the goals on this PC (docs/goals.md); the ladder unless changed.</summary>
    GoalsView GoalsView { get; set; }

    /// <summary>The tab the Wants page last showed on this PC (docs/wants.md); the wants unless changed.</summary>
    WantsTab WantsTab { get; set; }

    /// <summary>What the calendar's bar last added on several picked days on this PC (docs/calendar.md); one event unless changed.</summary>
    PickedDaysAdd PickedDaysAdd { get; set; }

    /// <summary>The year the January nudge was last put away with Not now on this PC (docs/reviews.md); null for never.</summary>
    int? NewYearDismissed { get; set; }

    /// <summary>The Day Dial's wake and bed times, snap and making room on this PC (docs/day-dial.md).</summary>
    DialOptions Dial { get; set; }

    /// <summary>Dev builds only: another Supabase project to use from the next app start.</summary>
    BackendEnvironment? BackendOverride { get; set; }

    /// <summary>The main window's last position, restored at start-up when it still fits a screen.</summary>
    WindowPlacement? MainWindowPlacement { get; set; }

    /// <summary>Where each mini window was last and whether it was pinned, by its name.</summary>
    IReadOnlyDictionary<string, MiniWindowState> MiniWindows { get; set; }

    /// <summary>The folder the weekly export writes into, or null when it is off (docs/backup.md).</summary>
    string? WeeklyBackupFolder { get; set; }

    /// <summary>When the last weekly export was written; the next is due a week after it.</summary>
    DateTimeOffset? WeeklyBackupWritten { get; set; }

    /// <summary>When a check for updates last reached the channel (docs/setup/signing-and-releases.md); null before the first.</summary>
    DateTimeOffset? UpdatesCheckedAt { get; set; }

    /// <summary>The version that check found waiting, or null when it found none; a new start checks again to show it.</summary>
    string? UpdateFound { get; set; }

    /// <summary>Whether Tally follows the window in front on this PC (docs/tally.md); off until the owner turns it on.</summary>
    bool TallyOn { get; set; }

    /// <summary>This install's own random id, made the first time it is asked for; Tally's rows name it (docs/tally.md).</summary>
    string DeviceId { get; }
}
