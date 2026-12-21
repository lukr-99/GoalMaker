using System.IO;
using System.Text.Json.Nodes;
using GoalMaker.App.Localization;
using GoalMaker.App.Shell;
using GoalMaker.Core.Backend;
using GoalMaker.Core.Planning;
using GoalMaker.Core.Settings;
using GoalMaker.Core.Sync;
using GoalMaker.Infrastructure.Replica;
using GoalMaker.Infrastructure.Sync;
using Microsoft.Extensions.Time.Testing;

namespace GoalMaker.App.Tests;

/// <summary>
/// The planner's data layer for view-model tests: a real replica on a throwaway file, fake time
/// (Friday 18 September 2026, 14:00, UTC) and settings, and no server.
/// </summary>
internal sealed class TestPlanner : IDisposable
{
    public const string Owner = "11111111-1111-1111-1111-111111111111";
    private readonly string folder = Path.Combine(Path.GetTempPath(), "goalmaker-tests", Guid.NewGuid().ToString("N"));
    private readonly SqliteReplica replica;
    private readonly NewRows rows;

    public TestPlanner()
    {
        Time.SetLocalTimeZone(TimeZoneInfo.Utc);
        var catalog = ContractResources.SyncedTables();
        replica = new SqliteReplica(Path.Combine(folder, "replica.db"), catalog, ReplicaMigrator.BuiltIn());
        Sync = new SyncCoordinator(new SyncEngine(catalog, replica, new NoRemote(), Time), replica, Time, TimeSpan.FromSeconds(2));
        rows = new NewRows(catalog, () => Owner, Time);
        Areas = new AreaList(replica, rows, ["violet", "blue"], () => { });
        Tags = new TagList(replica, rows, () => { });
        Projects = new ProjectList(replica, rows, () => { });
        Tasks = new TaskList(replica, rows, Areas, Tags, Projects, () => { }, () => PlanningDay.Of(Time.GetLocalNow().DateTime, Settings.DayStartHour));
        Reminders = new ReminderList(replica, rows, () => { }, () => TimeZoneInfo.Utc);
        Steps = new StepList(replica, rows, () => { });
        Rituals = new RitualRunList(replica, rows, () => { });
        Goals = new GoalList(replica, rows, () => { });
        Habits = new HabitList(replica, rows, () => { });
        Reviews = new ReviewList(replica, rows, () => { });
        Wants = new WantList(replica, rows, () => { }, () => PlanningDay.Of(Time.GetLocalNow().DateTime, Settings.DayStartHour));
        LifeGoals = new LifeGoalList(replica, rows, () => { });
        Events = new EventList(replica, rows, () => { });
        Quotes = new QuoteList(replica, rows, () => { });
        Tally = new TallyList(replica, rows, () => Settings.DeviceId, () => { });
    }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 9, 18, 14, 0, 0, TimeSpan.Zero));

    public FakeSettings Settings { get; } = new();

    public FormatStrings Strings { get; } = new();

    public SyncCoordinator Sync { get; }

    public AreaList Areas { get; }

    public TagList Tags { get; }

    public TaskList Tasks { get; }

    public ReminderList Reminders { get; }

    public StepList Steps { get; }

    public RitualRunList Rituals { get; }

    public GoalList Goals { get; }

    public HabitList Habits { get; }

    public ReviewList Reviews { get; }

    public WantList Wants { get; }

    public LifeGoalList LifeGoals { get; }

    public EventList Events { get; }

    public QuoteList Quotes { get; }

    public TallyList Tally { get; }

    public ProjectList Projects { get; }

    /// <summary>The replica itself, for tests that write a row the app can't.</summary>
    public IReplica Replica => replica;

    public TickSound Tick { get; } = new();

    public TaskItem Task(string title) => Tasks.All().Single(task => task.Title == title);

    /// <summary>A device's minutes on a day, as its tally_days row arrives from the server.</summary>
    public void TallyDay(DateOnly day, string kind, string category, int minutes, string? project = null)
    {
        var row = rows.Create("tally_days", new Dictionary<string, JsonNode?>
        {
            ["day"] = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["device"] = kind == TallyRules.Phone ? "e2e57000-0000-4000-8000-00000000bbbb" : "d1e57000-0000-4000-8000-00000000aaaa",
            ["device_kind"] = kind,
            ["category"] = category,
            ["project_id"] = project,
            ["minutes"] = minutes,
        })!;
        replica.Put("tally_days", row);
    }

    public void Dispose()
    {
        Sync.Dispose();
        replica.Dispose();
        Tick.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // Best effort on Windows; the temp folder is cleaned eventually.
        }
    }

    /// <summary>Text as its key, with any arguments in brackets: "Plan.Outcome(1 to tomorrow)".</summary>
    internal sealed class FormatStrings : IStrings
    {
        public string Get(string key, params object[] arguments) =>
            arguments.Length == 0 ? key : $"{key}({string.Join(",", arguments)})";
    }

    internal sealed class FakeSettings : ISettingsStore
    {
        public Appearance Appearance { get; set; } = Appearance.Default;

        public int DayStartHour { get; set; } = PlanningDay.DefaultStartHour;

        public QuietHours QuietHours { get; set; } = QuietHours.Off;

        public TimeOnly? PlanTomorrowReminder { get; set; } = RitualReminder.DefaultTime;

        public TimeOnly? WeeklyReviewReminder { get; set; } = ReviewReminder.DefaultTime;

        public int WeeklyReviewWeekday { get; set; } = ReviewReminder.DefaultWeekday;

        public TimeOnly? MonthlyReviewReminder { get; set; } = ReviewReminder.DefaultTime;

        public DateTimeOffset? RemindedUntil { get; set; }

        public DateTimeOffset? SignedInAt { get; set; }

        public string? QuickAddHotkey { get; set; }

        public ComposerMode ComposerMode { get; set; }

        public bool NavigationCollapsed { get; set; }

        public BackendEnvironment? BackendOverride { get; set; }

        public WindowPlacement? MainWindowPlacement { get; set; }

        public TimeOnly? WantsReadyReminder { get; set; }

        public WhyFrequency WhyReminder { get; set; } = WhyFrequency.Off;

        public IReadOnlyList<string> PinnedPlaces { get; set; } = [];

        public IReadOnlyList<string> FoldedBoardColumns { get; set; } = [];

        public IReadOnlyList<string> PinnedProjects { get; set; } = [];

        public IReadOnlyList<string> RecentProjects { get; set; } = [];

        public IReadOnlyList<string> RecentSearches { get; set; } = [];

        public GoalsView GoalsView { get; set; }

        public WantsTab WantsTab { get; set; }

        public PickedDaysAdd PickedDaysAdd { get; set; }

        public int? NewYearDismissed { get; set; }

        public IReadOnlyDictionary<string, MiniWindowState> MiniWindows { get; set; } = new Dictionary<string, MiniWindowState>(StringComparer.Ordinal);

        public string? WeeklyBackupFolder { get; set; }

        public DateTimeOffset? WeeklyBackupWritten { get; set; }

        public DateTimeOffset? UpdatesCheckedAt { get; set; }

        public string? UpdateFound { get; set; }

        public DialOptions Dial { get; set; } = DialOptions.Default;

        public bool TallyOn { get; set; }

        public string DeviceId { get; } = Guid.NewGuid().ToString();
    }

    private sealed class NoRemote : IRemoteTables
    {
        public Task<JsonObject> UpsertAsync(string table, JsonObject row, CancellationToken cancellationToken) =>
            throw new RemoteUnavailableException("offline");

        public Task<IReadOnlyList<JsonObject>> PullAsync(string table, string? from, RowCursor? after, int limit, CancellationToken cancellationToken) =>
            throw new RemoteUnavailableException("offline");
    }
}
