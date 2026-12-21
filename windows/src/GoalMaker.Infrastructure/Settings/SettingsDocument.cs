using GoalMaker.Core.Planning;
using GoalMaker.Core.Settings;

namespace GoalMaker.Infrastructure.Settings;

/// <summary>The settings file's shape. Version 1; fields added in M2 (appearance, quiet hours) read as defaults from older files.</summary>
public sealed record SettingsDocument
{
    public int Version { get; init; } = 1;

    public string? ThemeId { get; init; }

    public ThemeMode ThemeMode { get; init; } = ThemeMode.System;

    public bool PureBlack { get; init; }

    public ReduceMotion ReduceMotion { get; init; } = ReduceMotion.System;

    public bool CompletionSound { get; init; }

    public bool CompactHabits { get; init; }

    public int DayStartHour { get; init; } = PlanningDay.DefaultStartHour;

    public TimeOnly DialWake { get; init; } = DialOptions.Default.Wake;

    public TimeOnly DialBed { get; init; } = DialOptions.Default.Bed;

    public int DialSnap { get; init; } = DialOptions.Default.Snap;

    public bool DialMakeRoom { get; init; } = DialOptions.Default.MakeRoom;

    public TimeOnly QuietHoursStart { get; init; }

    public TimeOnly QuietHoursEnd { get; init; }

    /// <summary>The evening reminder's time; missing from older files reads as 20:00, null means off.</summary>
    public TimeOnly? PlanTomorrowReminder { get; init; } = RitualReminder.DefaultTime;

    public TimeOnly? WeeklyReviewReminder { get; init; } = ReviewReminder.DefaultTime;

    public int WeeklyReviewWeekday { get; init; } = ReviewReminder.DefaultWeekday;

    public TimeOnly? MonthlyReviewReminder { get; init; } = ReviewReminder.DefaultTime;

    public TimeOnly? WantsReadyReminder { get; init; } = WantReminder.DefaultTime;

    /// <summary>The why reminder's frequency by its key ("weekly"); missing from older files reads as weekly.</summary>
    public string? WhyReminder { get; init; }

    public DateTimeOffset? RemindedUntil { get; init; }

    /// <summary>When the owner last signed in on this PC; missing from older files starts the week anew.</summary>
    public DateTimeOffset? SignedInAt { get; init; }

    public string? QuickAddHotkey { get; init; }

    /// <summary>Quick-add or chat (M7); missing from older files reads as quick-add.</summary>
    public ComposerMode ComposerMode { get; init; } = ComposerMode.QuickAdd;

    public bool NavigationCollapsed { get; init; }

    public string? BackendUrl { get; init; }

    public string? BackendKey { get; init; }

    public WindowPlacement? MainWindowPlacement { get; init; }

    public Dictionary<string, MiniWindowState>? MiniWindows { get; init; }

    public List<string>? PinnedPlaces { get; init; }

    public List<string>? FoldedBoardColumns { get; init; }

    public List<string>? PinnedProjects { get; init; }

    public List<string>? RecentProjects { get; init; }

    public List<string>? RecentSearches { get; init; }

    /// <summary>The ladder or the list; missing from older files reads as the ladder.</summary>
    public GoalsView GoalsView { get; init; } = GoalsView.Ladder;

    /// <summary>The wants or the needs; missing from older files reads as the wants.</summary>
    public WantsTab WantsTab { get; init; } = WantsTab.Wants;

    /// <summary>One event or a task on each day; missing from older files reads as one event.</summary>
    public PickedDaysAdd PickedDaysAdd { get; init; } = PickedDaysAdd.OneEvent;

    public int? NewYearDismissed { get; init; }

    public string? WeeklyBackupFolder { get; init; }

    public DateTimeOffset? WeeklyBackupWritten { get; init; }

    public DateTimeOffset? UpdatesCheckedAt { get; init; }

    public string? UpdateFound { get; init; }

    public bool TallyOn { get; init; }

    public string? DeviceId { get; init; }
}
