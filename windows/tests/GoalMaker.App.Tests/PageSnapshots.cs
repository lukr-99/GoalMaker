using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GoalMaker.App.Controls;
using GoalMaker.App.Localization;
using GoalMaker.App.Shell;
using GoalMaker.App.Startup;
using GoalMaker.App.Theming;
using GoalMaker.App.ViewModels;
using GoalMaker.App.Views;
using GoalMaker.Core.Account;
using GoalMaker.Core.Activity;
using GoalMaker.Core.Assistant;
using GoalMaker.Core.Auth;
using GoalMaker.Core.Composer;
using GoalMaker.Core.Connector;
using GoalMaker.Core.Planning;
using GoalMaker.Core.Notices;
using GoalMaker.Core.Problems;
using GoalMaker.Core.Settings;
using GoalMaker.Infrastructure.Sync;

namespace GoalMaker.App.Tests;

/// <summary>
/// Renders pages offscreen to PNG files for a look at the layout without opening a window, so nothing
/// on the desktop moves or takes focus. Explicit: run with
/// <c>dotnet test --project tests/GoalMaker.App.Tests -- --explicit only</c>; the files land in
/// GOALMAKER_SNAPSHOTS, or in goalmaker-snapshots under the temp folder.
/// </summary>
public sealed class PageSnapshots
{
    private static readonly DateOnly Today = new(2026, 9, 18);

    // The About page in every theme, light and dark, tall enough to show all of it. Reduce motion is on,
    // so each block is in place rather than caught mid-rise.
    [Fact(Explicit = true)]
    public void About() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var backend = new GoalMaker.Core.Backend.BackendEnvironment("https://example.supabase.co", "key");
        var about = new AboutViewModel(new GoalMaker.Core.About.AppInfo("1.16.0", false, backend, backend), strings, _ => { });
        foreach (var id in new[] { "track", "electric", "night", "sunrise" })
        {
            foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Dark, GoalMaker.Core.Settings.ThemeMode.Light })
            {
                theme.Apply(Appearance.Default with { ThemeId = id, Mode = mode, ReduceMotion = ReduceMotion.On });
                Save(new AboutPage(about), folder, $"about-{id}-{mode}".ToLowerInvariant(), new Size(852, 2100));
            }
        }
    });

    // The Focus Board (docs/focus.md) at a wide, the normal and a narrow window, light and dark, empty,
    // and with the add panel searching. A new page per look (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void FocusBoard() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        FocusViewModel Board() => new(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, theme.AreaBrush, planner.Time, action => action());

        foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Light, GoalMaker.Core.Settings.ThemeMode.Dark })
        {
            theme.Apply(planner.Settings.Appearance with { Mode = mode });
            Save(new FocusPage(Board()), folder, $"focus-empty-{mode}".ToLowerInvariant());
        }

        Add(planner, "Hand in the internship form @School", Today.AddDays(-2));
        Add(planner, "Renew the ISIC card @School", Today.AddDays(3));
        Add(planner, "Call the insurance about the bike @Home", null);
        Add(planner, "Book the dentist", Today.AddDays(9));
        Add(planner, "Studijní: zrušit dipl. práci @School", null);
        Add(planner, "Buy a birthday present for Eva @Home", Today.AddDays(5));
        Add(planner, "Read about sourdough", null);
        Add(planner, "Fix the bike light", null);
        foreach (var title in new[] { "Hand in the internship form", "Renew the ISIC card", "Call the insurance about the bike", "Book the dentist", "Studijní: zrušit dipl. práci" })
        {
            planner.Tasks.SetFocusPosition(planner.Task(title).Id, FocusBoardRules.AppendPosition(planner.Tasks.All()));
        }

        foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Light, GoalMaker.Core.Settings.ThemeMode.Dark })
        {
            theme.Apply(planner.Settings.Appearance with { Mode = mode });
            var name = mode.ToString().ToLowerInvariant();
            Save(new FocusPage(Board()), folder, $"focus-wide-{name}", new Size(1280, 760));
            Save(new FocusPage(Board()), folder, $"focus-normal-{name}");
            Save(new FocusPage(Board()), folder, $"focus-narrow-{name}", new Size(520, 760));
        }

        foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Light, GoalMaker.Core.Settings.ThemeMode.Dark })
        {
            theme.Apply(planner.Settings.Appearance with { Mode = mode });
            var searching = Board();
            searching.ShowAddDialogCommand.Execute(null);
            searching.Query = "bi";
            Save(new FocusPage(searching), folder, $"focus-narrow-add-panel-{mode}".ToLowerInvariant(), new Size(520, 760));
        }
    });

    [Fact(Explicit = true)]
    public void PlanTomorrow() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.Appearance = Appearance.Default with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark };
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "File the receipts", Today.AddDays(-2));
        Add(planner, "Review budget 18:00 @Home every monday", Today);
        Add(planner, "Call the bank", Today);
        Add(planner, "Stretch !", Today);
        Add(planner, "Pack gym bag 7:00", Today.AddDays(1));
        Add(planner, "Read about sourdough", null);
        Add(planner, "Book the dentist", null);
        using var theme = Theme(planner);
        PlanViewModel? plan = null;
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day.AddDays(1), action => action(), () => plan?.Start());
        plan = new PlanViewModel(
            planner.Tasks, planner.Areas, composer, planner.Settings, strings, planner.Time, theme.AreaBrush, planner.Tick, _ => { }, action => action());
        var page = new PlanPage(plan);

        plan.Review[1].ChooseTomorrowCommand.Execute(null);
        plan.Review[2].PickedDate = new DateTime(2026, 9, 25);
        plan.Review[3].ChooseDoneCommand.Execute(null);
        Save(page, folder, "plan-1-today-partly-decided");

        plan.Review[0].ChooseDropCommand.Execute(null);
        plan.NextCommand.Execute(null);
        plan.Tomorrow.First(row => row.Title == "Review budget").ToggleCommand.Execute(null);
        plan.IsInboxExpanded = true;
        composer.NewTaskTitle = "Water plants tomorrow #home";
        Save(page, folder, "plan-2-tomorrow");

        plan.NextCommand.Execute(null);
        Save(page, folder, "plan-3-done");
    });

    [Fact(Explicit = true)]
    public void TodayWithAReminder() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Call the bank 17:00", Today);
        Add(planner, "Stretch !", Today);
        Add(planner, "Buy milk", Today);
        using var theme = Theme(planner);
        var reminders = new ReminderService(planner.Reminders, planner.Tasks, new Unarmed(), planner.Settings, planner.Time);
        reminders.AddBefore(planner.Task("Call the bank").Id, 15);
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), () => { });
        var today = new ListViewModel(
            ListKind.Today,
            planner.Tasks,
            planner.Areas,
            composer,
            planner.Sync,
            planner.Settings,
            strings,
            planner.Time,
            theme.AreaBrush,
            () => true,
            planner.Tick,
            action => action(),
            reminders: reminders);
        Save(new TodayPage(today), folder, "today-with-a-reminder");
    });

    // Plan tomorrow and Send are primary buttons, the title and checks are the accent: each in its own
    // theme color, never Windows' accent, in every theme and mode. A new page per look (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void TodayAccentInEveryTheme() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Call the bank 17:00", Today);
        Add(planner, "Stretch !", Today);
        Add(planner, "Buy milk", Today);
        using var theme = Theme(planner);
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), () => { });
        composer.NewTaskTitle = "Water the plants";
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action());
        foreach (var option in ContractResources.Themes().Themes)
        {
            foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Light, GoalMaker.Core.Settings.ThemeMode.Dark })
            {
                theme.Apply(planner.Settings.Appearance with { ThemeId = option.Id, Mode = mode });
                Save(new TodayPage(today), folder, $"accent-today-{option.Id}-{mode}".ToLowerInvariant(), new Size(852, 420));
            }
        }
    });

    [Fact(Explicit = true)]
    public void TrayAndQuickAdd() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "File the receipts", Today.AddDays(-1));
        Add(planner, "Stretch !", Today);
        Add(planner, "Call the bank 17:00", Today);
        Add(planner, "Buy milk", Today);
        using var theme = Theme(planner);
        var flyout = new TrayFlyoutViewModel(
            planner.Tasks, planner.Areas, planner.Settings, strings, planner.Time, theme.AreaBrush, action => action(), () => { }, () => { });
        flyout.Rows[1].IsDone = true;
        Save(new Shell.TrayFlyout(flyout), folder, "tray-flyout", new Size(340, 420));

        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, _ => null, action => action());
        composer.NewTaskTitle = "Look up train times tomorrow 9:00 #travel";
        var box = new Shell.QuickAddWindow(composer, strings, new TextScale(action => action(), readSystem: false));
        var content = (FrameworkElement)box.Content;
        box.Content = null;
        Save(content, folder, "quick-add", new Size(592, 190));
    });

    [Fact(Explicit = true)]
    public void QuickChat() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.ComposerMode = ComposerMode.Chat;
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Call the bank 17:00", Today);
        Add(planner, "Buy milk", Today);
        using var theme = Theme(planner);
        var assistant = new SnapshotAssistant();
        var chat = new ChatViewModel(
            assistant, new SnapshotAuth(), planner.Sync, planner.Settings, strings, planner.Time, action => action(), () => { });
        ComposerViewModel Composer(Func<DateOnly, DateOnly?> day) => new(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day, action => action(), chat: chat);
        _ = chat.SendAsync("add call the bank tomorrow at 9");
        _ = chat.SendAsync("what's on today?");
        assistant.Waiting = true;
        _ = chat.SendAsync("move buy milk to Friday");

        var composer = Composer(_ => null);
        var box = new Shell.QuickAddWindow(composer, strings, new TextScale(action => action(), readSystem: false));
        var content = (FrameworkElement)box.Content;
        box.Content = null;
        Save(content, folder, "quick-chat", new Size(592, 460));

        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, Composer(day => day), planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action());
        Save(new TodayPage(today), folder, "today-with-chat");

        // The thread in every theme, light and dark, since its depth and colors come from each palette.
        // Detached content doesn't hear the application's resources change, so each look is built anew.
        foreach (var id in new[] { "track", "electric", "night", "sunrise" })
        {
            foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Dark, GoalMaker.Core.Settings.ThemeMode.Light })
            {
                theme.Apply(Appearance.Default with { ThemeId = id, Mode = mode });
                var look = $"{id}-{mode}".ToLowerInvariant();
                var themed = new Shell.QuickAddWindow(Composer(_ => null), strings, new TextScale(action => action(), readSystem: false));
                var themedContent = (FrameworkElement)themed.Content;
                themed.Content = null;
                Save(themedContent, folder, $"quick-chat-{look}", new Size(592, 460));
                Save(new TodayPage(today), folder, $"today-with-chat-{look}");
            }
        }

        theme.Apply(planner.Settings.Appearance);

        chat.ClearCommand.Execute(null);
        planner.Sync.SyncNowAsync(CancellationToken.None).GetAwaiter().GetResult();
        Save(new TodayPage(today), folder, "today-chat-offline");
    });

    [Fact(Explicit = true)]
    public void AreasAndAFilteredList() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Fix the shelf @Home #weekend", Today);
        Add(planner, "Send the invoice @Work", Today);
        Add(planner, "Buy stamps @Home #errand", Today);
        planner.Areas.Create("Health");
        planner.Areas.Archive(planner.Areas.Create("Garden")!.Id);
        planner.Areas.SetEmoji(planner.Areas.Find("Home")!.Id, "ðŸ ");
        using var theme = Theme(planner);
        Save(new AreasPage(new AreasViewModel(planner.Areas, planner.Tags, strings, theme.AreaBrush, action => action())), folder, "areas-and-tags");

        var filter = new ListFilterState();
        filter.SetArea(planner.Areas.Find("Home")!.Id);
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), () => { });
        var today = new ListViewModel(
            ListKind.Today,
            planner.Tasks,
            planner.Areas,
            composer,
            planner.Sync,
            planner.Settings,
            strings,
            planner.Time,
            theme.AreaBrush,
            () => true,
            planner.Tick,
            action => action(),
            tags: planner.Tags,
            filter: filter,
            filters: new ListFiltersViewModel(planner.Areas, planner.Tags, filter, strings, theme.AreaBrush, action => action()),
            goals: planner.Goals);
        planner.Goals.Add(new GoalDraft("3 runs", GoalHorizon.Week, Today, GoalRules.ModeTasks));
        planner.Goals.Add(new GoalDraft("Book the dentist", GoalHorizon.Week, Today));
        today.IsWeekGoalsExpanded = true;
        Save(new TodayPage(today), folder, "today-filtered-dark");
        theme.Apply(planner.Settings.Appearance with { Mode = GoalMaker.Core.Settings.ThemeMode.Light });
        Save(new TodayPage(today), folder, "today-filtered-light");
    });

    [Fact(Explicit = true)]
    public void TaskDetailsAndTheArchive() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.Appearance = Appearance.Default with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark };
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Book the train to Brno 18:00 @Home #travel", Today.AddDays(2));
        var task = planner.Task("Book the train to Brno");
        planner.Tasks.SetNotes(task.Id, "Check the **passport** first.\n- Window seat\n- *Quiet* coach\nTimes at https://www.cd.cz/en/.");
        planner.Tasks.SetDeadline(task.Id, Today.AddDays(5));
        planner.Tasks.SetRecurrence(task.Id, "FREQ=WEEKLY;BYDAY=SU");
        planner.Tags.FindOrCreate("weekend");
        planner.Steps.Add(task.Id, "Compare prices");
        planner.Steps.SetDone(planner.Steps.Add(task.Id, "Pick a seat")!.Id, true);
        using var theme = Theme(planner);
        var detail = new TaskDetailViewModel(planner.Tasks, planner.Areas, planner.Tags, planner.Steps, strings, planner.Time, action => action(), _ => { });
        detail.Load(task.Id, Startup.AppPage.Today);
        Save(new TaskPage(detail), folder, "task-details", new Size(852, 1400));

        Add(planner, "Call the bank", Today);
        Add(planner, "Buy milk", Today);
        planner.Tasks.SetDone(planner.Task("Call the bank").Id, true);
        planner.Time.Advance(TimeSpan.FromHours(2));
        planner.Tasks.SetDone(planner.Task("Buy milk").Id, true);
        var archive = new ArchiveViewModel(planner.Tasks, planner.Areas, planner.Tags, planner.Projects, strings, _ => null, action => action(), _ => { });
        Save(new ArchivePage(archive), folder, "archive");
    });

    [Fact(Explicit = true)]
    public void ActivityAndTheConnectorCard() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.Appearance = Appearance.Default with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark };
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);

        var activity = new ActivityViewModel(new SnapshotLog(), strings, () => { });
        activity.RefreshAsync().GetAwaiter().GetResult();
        Save(new ActivityPage(activity), folder, "activity");

        var connector = new ConnectorViewModel(new SnapshotLinks(), "https://example.supabase.co", strings, _ => { });
        connector.CreateCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        connector.CopyCommand.Execute(null);
        Save(OnPage(new Controls.ConnectorPanel { DataContext = connector }), folder, "connector-card", new Size(760, 480));
        connector.HideNewUrlCommand.Execute(null);
        connector.RevokeCommand.Execute(null);
        Save(OnPage(new Controls.ConnectorPanel { DataContext = connector }), folder, "connector-card-revoking", new Size(760, 400));
    });

    private static void Add(TestPlanner planner, string line, DateOnly? day)
    {
        var draft = ComposerParser.Parse(line, planner.Time.GetLocalNow().DateTime) with { PlannedDate = day };
        Assert.NotNull(planner.Tasks.Add(draft));
        planner.Time.Advance(TimeSpan.FromSeconds(1));
    }

    // The Day Dial (docs/day-dial.md): today, a block held mid-drag, and tomorrow, in two themes.
    [Fact(Explicit = true)]
    public void DayDial() => OnUiThread(folder =>
    {
        var size = new Size(1250, 940);
        foreach (var (themeId, mode) in new[] { ("track", GoalMaker.Core.Settings.ThemeMode.Dark), ("sunrise", GoalMaker.Core.Settings.ThemeMode.Light), ("night", GoalMaker.Core.Settings.ThemeMode.Dark), ("electric", GoalMaker.Core.Settings.ThemeMode.Light) })
        {
            using var planner = new TestPlanner();
            var strings = new ResourceStrings(Application.Current);
            planner.Settings.Appearance = Appearance.Default with { ThemeId = themeId, Mode = mode };
            using var theme = Theme(planner);
            DialSeed(planner);
            DialViewModel Face() => new(
                planner.Tasks, planner.Areas, planner.Habits,
                new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action()),
                planner.Events, planner.Settings, strings, theme.SwatchBrush, planner.Time, planner.Tick, action => action(), _ => { }, () => { });

            using var today = Face();
            var page = new DialPage(today, theme);
            Save(page, folder, $"dial-today-{themeId}", size);

            // Lunch held and dragged towards the report, not let go: the ghost and the neighbours show.
            var ring = (DialRing)page.FindName("Ring");
            var lunch = ring.Children.OfType<DialArc>().Single(arc => arc.Item.Title == "Lunch with Sam");
            Assert.True(ring.Press(OnRing(ring, 13 * 60), lunch));
            ring.DragTo(OnRing(ring, (12 * 60) + 15));
            ring.DragTo(OnRing(ring, (11 * 60) + 15));
            Save(page, folder, $"dial-drag-{themeId}", size);
            ring.LetGo(OnRing(ring, (11 * 60) + 15));
            Save(page, folder, $"dial-moved-{themeId}", size);

            using var tomorrow = Face();
            tomorrow.IsTomorrow = true;
            Save(new DialPage(tomorrow, theme), folder, $"dial-tomorrow-{themeId}", size);
        }
    });

    private static Point OnRing(DialRing ring, int minute) =>
        DialGeometry.At(new Point(ring.Width / 2, ring.Height / 2), DialRules.RingRadius, minute);

    private static void DialSeed(TestPlanner planner)
    {
        var work = planner.Areas.Create("Work")!;
        var home = planner.Areas.Create("Home")!;
        string Plan(string title, int day, string? at, int? length, string? area = null)
        {
            var draft = new ComposerDraft(title, Today.AddDays(day), at is null ? null : TimeOnly.Parse(at, System.Globalization.CultureInfo.InvariantCulture), [], area, null, false, false, null, null, [], length);
            var id = planner.Tasks.Add(draft)!.Id;
            planner.Time.Advance(TimeSpan.FromSeconds(1));
            return id;
        }

        planner.Tasks.SetDone(Plan("Morning run", 0, "07:30", 45), true);
        planner.Tasks.SetTopPriority(Plan("Write the quarter report", 0, "09:00", 120, work.Name), true);
        Plan("Team call", 0, "10:30", 45, work.Name);
        Plan("Lunch with Sam", 0, "12:30", 60);
        Plan("Review the budget", 0, "15:00", 60, work.Name);
        Plan("Fix the kitchen shelf", 0, "17:30", 90, home.Name);
        Plan("Cook dinner", 0, "19:00", 45, home.Name);
        Plan("Read a chapter", 0, "22:00", null);
        Plan("Answer the landlord", 0, null, 20, home.Name);
        Plan("Order contact lenses", 0, null, null);
        Plan("Renew the bus pass", -2, null, 15);
        Plan("Dentist check", 1, "08:30", 45);
        planner.Tasks.SetTopPriority(Plan("Prepare slides", 1, "10:00", 90, work.Name), true);
        Plan("Plan the trip", 1, "18:00", 60);
        Plan("Water the plants", 1, null, 10, home.Name);
        foreach (var (name, emoji, at) in new[] { ("Vitamins", "💊", (TimeOnly?)new TimeOnly(8, 0)), ("Stretch", "🧘", new TimeOnly(21, 0)), ("Walk", "🚶", null) })
        {
            planner.Habits.Add(new HabitDraft(name, Today.AddDays(-20)) { Emoji = emoji, RemindAt = at });
        }

        planner.Events.Add(new EventDraft("Visitors from Brno", Today, Today.AddDays(1), null, null));
    }

    [Fact(Explicit = true)]
    public void GoalsPageAndEditor() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        var year = planner.Goals.Add(new GoalDraft("Run a half marathon", GoalHorizon.Year, Today, Emoji: "ðŸƒ"))!;
        var month = planner.Goals.Add(new GoalDraft("Run 80 km", GoalHorizon.Month, Today, GoalRules.ModeNumber, ParentId: year.Id, Target: 80, Unit: "km"))!;
        planner.Goals.LogAmount(month.Id, Today, 32.5);
        var week = planner.Goals.Add(new GoalDraft("3 runs this week", GoalHorizon.Week, Today, GoalRules.ModeTasks, ParentId: month.Id))!;
        Add(planner, "Morning run", Today);
        Add(planner, "Long run", Today.AddDays(1));
        planner.Tasks.SetGoal(planner.Task("Morning run").Id, week.Id);
        planner.Tasks.SetGoal(planner.Task("Long run").Id, week.Id);
        planner.Tasks.SetDone(planner.Task("Morning run").Id, true);
        var book = planner.Goals.Add(new GoalDraft("Book the dentist", GoalHorizon.Week, Today))!;
        planner.Goals.SetStatus(book.Id, GoalRules.Done);
        planner.Goals.Add(new GoalDraft("Inbox zero", GoalHorizon.Day, Today));
        using var theme = Theme(planner);
        var goals = new GoalsViewModel(planner.Goals, planner.Tasks, planner.Settings, strings, planner.Time, () => true, action => action());
        var page = new GoalsPage(goals);
        Save(page, folder, "goals-by-period", new Size(852, 1100));

        goals.Edit(planner.Goals.Find(month.Id)!);
        Save(page, folder, "goals-editor", new Size(852, 760));
    });

    // The redesign: the horizon rings, the four columns of compact cards, and next week, in a dark and a
    // light theme; then with a chain lit and with one ring's column shown. A new page per look
    // (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void GoalsRingsAndLadder() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        var (month, week) = SeedGoals(planner);

        using var theme = Theme(planner);
        GoalsPage Look(string themeId, GoalMaker.Core.Settings.ThemeMode mode, Action<GoalsViewModel>? focus = null)
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = themeId, Mode = mode });
            var goals = new GoalsViewModel(planner.Goals, planner.Tasks, planner.Settings, strings, planner.Time, () => true, action => action());
            focus?.Invoke(goals);
            return new GoalsPage(goals);
        }

        var size = new Size(1100, 1040);
        Save(Look("track", GoalMaker.Core.Settings.ThemeMode.Dark), folder, "goals-track-dark", size);
        Save(Look("electric", GoalMaker.Core.Settings.ThemeMode.Light), folder, "goals-electric-light", size);
        Save(Look("night", GoalMaker.Core.Settings.ThemeMode.Dark, goals => goals.Pick(month.Id)), folder, "goals-night-dark-chain", size);
        Save(Look("sunrise", GoalMaker.Core.Settings.ThemeMode.Light, goals => goals.ToggleFilter(GoalHorizon.Week)), folder, "goals-sunrise-light-week", size);
        Save(Look("track", GoalMaker.Core.Settings.ThemeMode.Light, goals => goals.Pick(week.Id)), folder, "goals-track-light-chain", size);
    });

    // The list view: the same goals grouped by period on compact rows, in a dark and a light theme. A new
    // page per look (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void GoalsListView() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        SeedGoals(planner);
        planner.Settings.GoalsView = GoalsView.List;

        using var theme = Theme(planner);
        GoalsPage Look(string themeId, GoalMaker.Core.Settings.ThemeMode mode)
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = themeId, Mode = mode });
            return new GoalsPage(new GoalsViewModel(planner.Goals, planner.Tasks, planner.Settings, strings, planner.Time, () => true, action => action()));
        }

        var size = new Size(1100, 1040);
        Save(Look("track", GoalMaker.Core.Settings.ThemeMode.Dark), folder, "goals-list-track-dark", size);
        Save(Look("electric", GoalMaker.Core.Settings.ThemeMode.Light), folder, "goals-list-electric-light", size);
    });

    // A year of goals down to today, with tasks, logged amounts and a chain; returns this month's running
    // goal and this week's, which feeds it.
    private static (GoalItem Month, GoalItem Week) SeedGoals(TestPlanner planner)
    {
        var monday = new DateOnly(2026, 9, 14);
        var run = planner.Goals.Add(new GoalDraft("Run 1 000 km in 2026", GoalHorizon.Year, Today, GoalRules.ModeNumber, Emoji: "\U0001F3C3", Target: 1000, Unit: "km"))!;
        planner.Goals.LogAmount(run.Id, new DateOnly(2026, 8, 30), 628);
        planner.Time.Advance(TimeSpan.FromSeconds(1));
        planner.Goals.LogAmount(run.Id, new DateOnly(2026, 9, 16), 12);
        var ship = planner.Goals.Add(new GoalDraft("Ship GoalMaker 2.0", GoalHorizon.Year, Today, GoalRules.ModeTasks, Emoji: "\U0001F680"))!;
        var read = planner.Goals.Add(new GoalDraft("Read 24 books", GoalHorizon.Year, Today, GoalRules.ModeNumber, Emoji: "\U0001F4DA", Target: 24, Unit: "books"))!;
        planner.Goals.LogAmount(read.Id, new DateOnly(2026, 9, 1), 16);
        planner.Time.Advance(TimeSpan.FromSeconds(1));
        planner.Goals.LogAmount(read.Id, new DateOnly(2026, 9, 12), 1);
        var month = planner.Goals.Add(new GoalDraft("Run 100 km in September", GoalHorizon.Month, Today, GoalRules.ModeNumber, ParentId: run.Id, Target: 100, Unit: "km"))!;
        planner.Goals.LogAmount(month.Id, new DateOnly(2026, 9, 10), 41);
        var milestone = planner.Goals.Add(new GoalDraft("Finish M8: Wants and Tally", GoalHorizon.Month, Today, GoalRules.ModeTasks, ParentId: ship.Id))!;
        planner.Goals.Add(new GoalDraft("Pass the Algorithms midterm", GoalHorizon.Month, Today, Emoji: "\U0001F393"));
        var week = planner.Goals.Add(new GoalDraft("Run 25 km", GoalHorizon.Week, monday, GoalRules.ModeNumber, ParentId: month.Id, Target: 25, Unit: "km"))!;
        planner.Goals.LogAmount(week.Id, monday.AddDays(1), 6);
        planner.Time.Advance(TimeSpan.FromSeconds(1));
        planner.Goals.LogAmount(week.Id, monday.AddDays(3), 5);
        var close = planner.Goals.Add(new GoalDraft("Close the Tally milestone", GoalHorizon.Week, monday, GoalRules.ModeTasks, ParentId: milestone.Id))!;
        var call = planner.Goals.Add(new GoalDraft("Call grandma", GoalHorizon.Week, monday, Emoji: "☎️"))!;
        planner.Goals.SetStatus(call.Id, GoalRules.Done);
        planner.Goals.Add(new GoalDraft("Write the rule editor", GoalHorizon.Day, Today, GoalRules.ModeTasks, ParentId: close.Id));
        planner.Goals.Add(new GoalDraft("Run 6 km", GoalHorizon.Day, Today, GoalRules.ModeNumber, ParentId: week.Id, Emoji: "\U0001F45F", Target: 6, Unit: "km"));
        foreach (var (title, goal, done) in new[]
        {
            ("Rule editor layout", close, true), ("Rule matching", close, true), ("Rule tests", close, false), ("Tally docs", close, false),
            ("Wants list", milestone, true), ("Wants cooldown", milestone, true), ("Tally stats", milestone, false),
            ("Release notes", ship, true), ("Sync fix", ship, true), ("Widgets", ship, false),
        })
        {
            Add(planner, title, Today);
            var task = planner.Task(title);
            planner.Tasks.SetGoal(task.Id, goal.Id);
            if (done)
            {
                planner.Tasks.SetDone(task.Id, true);
            }
        }

        return (month, week);
    }

    [Fact(Explicit = true)]
    public void BottomBarOnEveryPage() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        SeedGoals(planner);
        planner.Wants.Add(new WantDraft("Kindle", "Reading at night", Price: 3290, PickedDays: 0));
        planner.Wants.Add(new WantDraft("Standing desk", "My back after long days", Price: 12990));
        var water = planner.Habits.Add(new HabitDraft("Water", Today.AddDays(-30)) { Emoji = "💧", Measure = HabitRules.Count, Target = 8, Unit = "glasses" })!;
        planner.Habits.CheckIn(water.Id, Today, 5);
        planner.Habits.Add(new HabitDraft("Read", Today.AddDays(-30)) { Emoji = "📖", Measure = HabitRules.Amount, Target = 30, Unit = "min" });
        planner.Habits.Add(new HabitDraft("Swim", Today.AddDays(-30)) { Emoji = "🏊", Cadence = HabitRules.PerWeek, Times = 2 });
        using var theme = Theme(planner);
        var chat = new ChatViewModel(
            new SnapshotAssistant(), new SnapshotAuth(), planner.Sync, planner.Settings, strings, planner.Time, action => action(), () => { });

        // Each page with its bar empty (the plus) and typed (the send arrow and the preview), dark and light.
        // Detached content doesn't hear the application's resources change, so each look is built anew.
        foreach (var (id, mode) in new[] { ("track", GoalMaker.Core.Settings.ThemeMode.Dark), ("electric", GoalMaker.Core.Settings.ThemeMode.Light) })
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = id, Mode = mode });
            var look = $"{id}-{mode}".ToLowerInvariant();
            foreach (var typed in new[] { false, true })
            {
                var state = typed ? "typed" : "empty";
                var wants = new WantsViewModel(planner.Wants, planner.Settings, strings, planner.Time, action => action(), chat);
                wants.Bar.Line = typed ? "Kindle 3 290 Kč wait 2 weeks because I read on the train" : string.Empty;
                Save(new WantsPage(wants), folder, $"bar-wants-{state}-{look}");

                var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action(), chat: chat);
                habits.Bar.Line = typed ? "Swim 2 times a week 40 min" : string.Empty;
                Save(new HabitsPage(habits), folder, $"bar-habits-{state}-{look}");

                var goals = new GoalsViewModel(planner.Goals, planner.Tasks, planner.Settings, strings, planner.Time, () => true, action => action(), planner.Habits, chat);
                goals.Bar.Line = typed ? "Read 3 books this month" : string.Empty;
                Save(new GoalsPage(goals), folder, $"bar-goals-{state}-{look}", new Size(1100, 760));
            }

            // A want with no reason yet: the warning chip; and the panel the send opens for it.
            var wantsMissing = new WantsViewModel(planner.Wants, planner.Settings, strings, planner.Time, action => action(), chat);
            wantsMissing.Bar.Line = "Headphones 2 490 Kč";
            Save(new WantsPage(wantsMissing), folder, $"bar-wants-no-reason-{look}");
            wantsMissing.Bar.SendCommand.Execute(null);
            Save(new WantsPage(wantsMissing), folder, $"bar-wants-panel-{look}");

            // Today's bar, and the new task form its plus opens.
            var today = new ListViewModel(
                ListKind.Today, planner.Tasks, planner.Areas, new ComposerViewModel(
                    planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), chat: chat),
                planner.Sync, planner.Settings, strings, planner.Time, theme.AreaBrush, () => true, planner.Tick, action => action());
            Save(new TodayPage(today), folder, $"bar-today-empty-{look}");
            today.Composer.PressCommand.Execute(null);
            Save(new TodayPage(today), folder, $"bar-today-new-task-{look}");
        }

        // The quick chat: the button is the send arrow even with nothing typed.
        theme.Apply(planner.Settings.Appearance with { ThemeId = "track", Mode = GoalMaker.Core.Settings.ThemeMode.Dark });
        chat.IsChatChosen = true;
        var chatting = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action(), chat: chat);
        Save(new HabitsPage(chatting), folder, "bar-habits-chat-track-dark");
    });

    [Fact(Explicit = true)]
    public void HabitsPageAndEditor() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        var goal = planner.Goals.Add(new GoalDraft("Run 80 km", GoalHorizon.Month, Today, GoalRules.ModeNumber, Target: 80, Unit: "km"))!;
        var read = planner.Habits.Add(new HabitDraft("Read before bed", Today.AddDays(-120)) { Emoji = "ðŸ“–" })!;
        var water = planner.Habits.Add(new HabitDraft("Drink water", Today.AddDays(-60)) { Measure = HabitRules.Count, Target = 8, Unit = "glasses" })!;
        var run = planner.Habits.Add(new HabitDraft("Run", Today.AddDays(-90))
        {
            Cadence = HabitRules.PerWeek,
            Times = 3,
            Measure = HabitRules.Amount,
            Target = 5,
            Unit = "km",
            GoalId = goal.Id,
            Emoji = "ðŸƒ",
        })!;
        var gym = planner.Habits.Add(new HabitDraft("Gym", Today.AddDays(-45)) { Cadence = HabitRules.OnWeekdays, Weekdays = 21 })!;
        // A few months of history: most days read, water and runs often, the gym on its days.
        for (var back = 120; back >= 0; back--)
        {
            var day = Today.AddDays(-back);
            if (back % 9 != 3)
            {
                planner.Habits.CheckIn(read.Id, day);
            }

            if (back % 4 != 1 && day >= Today.AddDays(-60))
            {
                planner.Habits.CheckIn(water.Id, day, back % 3 == 0 ? 8 : 5);
            }

            if (back % 3 == 0 && day >= Today.AddDays(-90))
            {
                planner.Habits.CheckIn(run.Id, day, 6);
            }

            if (HabitRules.IsDue(gym, day) && back % 5 != 0 && day >= Today.AddDays(-45))
            {
                planner.Habits.CheckIn(gym.Id, day);
            }
        }

        planner.Habits.Skip(read.Id, Today.AddDays(-14));
        planner.Habits.Pause(gym.Id, Today.AddDays(-9));
        planner.Habits.Resume(gym.Id, Today.AddDays(-4));
        using var theme = Theme(planner);
        var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action());
        var page = new HabitsPage(habits);
        Save(page, folder, "habits", new Size(852, 900));

        habits.Edit(planner.Habits.Find(run.Id)!);
        Save(page, folder, "habits-editor", new Size(852, 1000));
    });

    // The habits redesign: Today with its habits panel beside the tasks (and under them where it is
    // narrow), and the Habits page with its summary and groups, dark and light. A new page per look
    // (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void HabitsRedesign() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Finish the Tally rule editor !", Today);
        Add(planner, "Thesis group standup 9:30", Today);
        Add(planner, "Dentist 14:00", Today);
        Add(planner, "Reply to Jana about the flat", Today);
        Add(planner, "Pick up the parcel", Today);
        planner.Tasks.SetDone(planner.Task("Thesis group standup").Id, true);

        // Checked in on each of the days before today, for a streak of that many.
        void Streak(HabitItem habit, int days, double value = 1)
        {
            for (var back = days; back >= 1; back--)
            {
                planner.Habits.CheckIn(habit.Id, Today.AddDays(-back), value);
            }
        }

        var water = planner.Habits.Add(new HabitDraft("Water", Today.AddDays(-60)) { Emoji = "💧", Measure = HabitRules.Count, Target = 8, Unit = "glasses" })!;
        Streak(water, 23, 8);
        planner.Habits.CheckIn(water.Id, Today, 5);
        var read = planner.Habits.Add(new HabitDraft("Read", Today.AddDays(-60)) { Emoji = "📖", Measure = HabitRules.Amount, Target = 30, Unit = "min" })!;
        Streak(read, 12, 30);
        planner.Habits.CheckIn(read.Id, Today, 20);
        var meditate = planner.Habits.Add(new HabitDraft("Meditate", Today.AddDays(-60)) { Emoji = "🧘" })!;
        Streak(meditate, 41);
        planner.Habits.CheckIn(meditate.Id, Today);
        var stretch = planner.Habits.Add(new HabitDraft("Stretch", Today.AddDays(-60)) { Emoji = "🤸" })!;
        Streak(stretch, 29);
        planner.Habits.Skip(stretch.Id, Today.AddDays(-4));
        var guitar = planner.Habits.Add(new HabitDraft("Guitar", Today.AddDays(-60)) { Emoji = "🎸" })!;
        Streak(guitar, 9);
        planner.Habits.Skip(guitar.Id, Today);
        var run = planner.Habits.Add(new HabitDraft("Run", Today.AddDays(-60)) { Emoji = "🏃", Cadence = HabitRules.PerWeek, Times = 3 })!;
        foreach (var back in new[] { 1, 3, 7, 8, 10, 14, 15, 17, 21, 22, 24, 28, 29, 31 })
        {
            planner.Habits.CheckIn(run.Id, Today.AddDays(-back));
        }

        var snacks = planner.Habits.Add(new HabitDraft("Snacks", Today.AddDays(-60))
        {
            Emoji = "🍪",
            Measure = HabitRules.Count,
            Target = 2,
            Unit = "snacks",
            Direction = HabitRules.AtMost,
        })!;
        planner.Habits.CheckIn(snacks.Id, Today.AddDays(-5), 3);
        planner.Habits.CheckIn(snacks.Id, Today, 1);
        var floss = planner.Habits.Add(new HabitDraft("Floss", Today.AddDays(-20)) { ShowOnToday = false })!;
        Streak(floss, 6);
        var cold = planner.Habits.Add(new HabitDraft("Cold shower", Today.AddDays(-90)) { Emoji = "🧊" })!;
        planner.Habits.SetArchived(cold.Id, true);

        using var theme = Theme(planner);
        var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action());
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action());
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action(), habitsPage: habits, habitList: planner.Habits);
        habits.IsArchivedExpanded = true;

        foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Dark, GoalMaker.Core.Settings.ThemeMode.Light })
        {
            var look = mode.ToString().ToLowerInvariant();
            theme.Apply(planner.Settings.Appearance with { Mode = mode });
            Save(new TodayPage(today), folder, $"today-habits-panel-{look}", new Size(1100, 860));
            Save(new HabitsPage(habits), folder, $"habits-page-{look}", new Size(1100, 1900));
        }

        // Narrow: the panel goes under the tasks. Hide done on, then every habit done for the all done card.
        theme.Apply(planner.Settings.Appearance with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark });
        Save(new TodayPage(today), folder, "today-habits-narrow-dark", new Size(620, 1500));
        habits.HideDone = true;
        Save(new HabitsPage(habits), folder, "habits-page-hide-done-dark", new Size(1100, 1500));
        today.HideDoneHabits = true;
        planner.Habits.CheckIn(water.Id, Today, 3);
        planner.Habits.CheckIn(read.Id, Today, 10);
        planner.Habits.CheckIn(stretch.Id, Today);
        planner.Habits.CheckIn(run.Id, Today);
        Save(new TodayPage(today), folder, "today-habits-all-done-dark", new Size(1100, 760));
        theme.Apply(planner.Settings.Appearance with { ThemeId = "electric", Mode = GoalMaker.Core.Settings.ThemeMode.Light });
        Save(new TodayPage(today), folder, "today-habits-all-done-electric-light", new Size(1100, 760));
        Save(Mini(MiniWindowContent.For(MiniPage.Today, today, habits), strings), folder, "mini-today-habits-electric-light", MiniWindow.DefaultSize);
    });

    [Fact(Explicit = true)]
    public void ProjectWorkInTheListsAndStats() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Fix the build 9:00 +GoalMaker", Today);
        Add(planner, "Dark widget @Home +GoalMaker", Today);
        Add(planner, "Crash on start ! +GoalMaker", Today);
        Add(planner, "Prune the roses +Garden", Today);
        Add(planner, "Buy milk @Home", Today);
        planner.Tasks.SetItemType(planner.Task("Dark widget").Id, ProjectRules.Idea);
        planner.Tasks.SetItemType(planner.Task("Crash on start").Id, ProjectRules.Bug);
        using var theme = Theme(planner);
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), () => { });
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time, theme.AreaBrush,
            () => true, planner.Tick, action => action(), projects: planner.Projects, openProject: _ => { });
        Save(new TodayPage(today), folder, "project-chips-today");

        var calendar = new CalendarViewModel(
            planner.Tasks, planner.Reminders, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, theme.AreaBrush, planner.Time, _ => { }, action => action(), _ => { });
        calendar.Open(Today);
        Save(new CalendarPage(calendar), folder, "project-chips-calendar", new Size(1000, 620));

        foreach (var title in new[] { "Fix the build", "Prune the roses", "Buy milk" })
        {
            planner.Tasks.SetDone(planner.Task(title).Id, true);
        }

        var archive = new ArchiveViewModel(planner.Tasks, planner.Areas, planner.Tags, planner.Projects, strings, theme.AreaBrush, action => action(), _ => { }, _ => { });
        Save(new ArchivePage(archive), folder, "project-chips-archive");

        // A few weeks of finished work, some of it for projects, for the stats page.
        foreach (var (back, project, count) in new[] { (1, "+GoalMaker", 3), (1, string.Empty, 2), (3, "+Garden", 2), (3, string.Empty, 4), (5, "+GoalMaker", 1) })
        {
            for (var index = 0; index < count; index++)
            {
                Add(planner, $"Week {back} thing {index} {project}", null);
                var task = planner.Tasks.All().Last();
                planner.Tasks.SetDone(task.Id, true);
                var row = planner.Replica.Get("tasks", task.Id)!;
                row["completed_at"] = JsonValue.Create($"{Today.AddDays(-7 * back):yyyy-MM-dd}T18:00:00.000000Z");
                planner.Replica.Queue("tasks", row);
            }
        }

        var stats = new StatsViewModel(
            planner.Tasks, planner.Goals, planner.Habits, planner.Reviews, planner.Settings, strings, planner.Time, action => action(),
            projects: planner.Projects);
        Save(new StatsPage(stats), folder, "stats-project-work", new Size(900, 900));
    });

    /// <summary>The 2026-10-03 backlog: a failed habit, a habit's reminder, a day put right, the January card, the year rows and the code paste.</summary>
    [Fact(Explicit = true)]
    public void BacklogChanges() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        theme.Apply(planner.Settings.Appearance with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark });

        var read = planner.Habits.Add(new HabitDraft("Read", Today.AddDays(-30)) { Emoji = "📖", RemindAt = new TimeOnly(21, 0) })!;
        var run = planner.Habits.Add(new HabitDraft("Run", Today.AddDays(-30)) { Emoji = "🏃", Cadence = HabitRules.PerWeek, Times = 3 })!;
        var water = planner.Habits.Add(new HabitDraft("Water", Today.AddDays(-30)) { Emoji = "💧", Measure = HabitRules.Count, Target = 8, Unit = "glasses" })!;
        for (var back = 1; back <= 9; back++)
        {
            planner.Habits.CheckIn(read.Id, Today.AddDays(-back));
        }

        planner.Habits.Fail(read.Id, Today);
        planner.Habits.CheckIn(run.Id, Today.AddDays(-2));
        planner.Habits.CheckIn(water.Id, Today, 3);
        Add(planner, "Call the bank 9:00", Today);
        Add(planner, "Water the plants", Today);

        var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action());
        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action());
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action(), habitsPage: habits, habitList: planner.Habits,
            goals: planner.Goals, reviews: planner.Reviews);
        Save(new TodayPage(today), folder, "backlog-today-failed-habit", new Size(1100, 760));
        Save(new HabitsPage(habits), folder, "backlog-habits-failed", new Size(1100, 1300));
        habits.Editor.OpenEdit(read);
        Save(new HabitsPage(habits), folder, "backlog-habit-form-reminder", new Size(1100, 1100));
        habits.Editor.IsOpen = false;

        // A day gone by, put right: its habits as cards, its tasks with a done box.
        var monday = Today.AddDays(-4);
        Add(planner, "File the receipts", monday);
        Add(planner, "Pay the rent", monday);
        planner.Tasks.FinishOn(planner.Task("Pay the rent").Id, monday, Today, TimeZoneInfo.Utc);
        var calendar = new CalendarViewModel(
            planner.Tasks, planner.Reminders, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, theme.AreaBrush, planner.Time,
            _ => { }, action => action(), habitsPage: habits, habitList: planner.Habits);
        calendar.Open(monday);
        Save(new CalendarPage(calendar), folder, "backlog-calendar-day-gone-by", new Size(1100, 900));

        // January: the card on Today, and the year rows on Reviews.
        planner.Time.SetUtcNow(new DateTimeOffset(2027, 1, 5, 12, 0, 0, TimeSpan.Zero));
        today.Refresh();
        Save(new TodayPage(today), folder, "backlog-today-january", new Size(1100, 760));
        var reviews = new ReviewsViewModel(planner.Reviews, planner.Settings, strings, planner.Time, (_, _) => { }, action => action());
        Save(new ReviewsPage(reviews), folder, "backlog-reviews-year-rows", new Size(900, 760));

        // The code step after Paste found nothing on the clipboard.
        var auth = new SnapshotAuth();
        var signIn = new SignInViewModel(
            auth, new SignInWatch(auth, planner.Settings, () => DateTimeOffset.Now), strings, devBackend: null, readClipboard: () => "hello")
        {
            Email = "me@example.com",
        };
        signIn.SendCodeCommand.Execute(null);
        signIn.PasteCodeCommand.Execute(null);
        Save(new SignInView { DataContext = signIn }, folder, "backlog-sign-in-paste", new Size(900, 700));
    });

    [Fact(Explicit = true)]
    public void CalendarPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        foreach (var (line, day) in new[]
        {
            ("Call the bank 9:00", Today),
            ("Water the plants", Today),
            ("File the receipts", Today.AddDays(-3)),
            ("Pack the gym bag 7:00", Today.AddDays(1)),
            ("Book the dentist", Today.AddDays(4)),
            ("Read about sourdough", Today.AddDays(4)),
            ("Fix the bike @Home", Today.AddDays(4)),
        })
        {
            var task = planner.Tasks.Add(ComposerParser.Parse(line, planner.Time.GetLocalNow().DateTime))!;
            planner.Tasks.Plan(task.Id, day);
        }

        planner.Tasks.SetDeadline(planner.Task("Book the dentist").Id, Today.AddDays(9));
        planner.Tasks.SetRecurrence(planner.Task("Water the plants").Id, "FREQ=DAILY");

        var calendar = new CalendarViewModel(
            planner.Tasks, planner.Reminders, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, _ => null, planner.Time, _ => { }, action => action());
        calendar.Open(Today);
        Save(new CalendarPage(calendar), folder, "calendar", new Size(1000, 620));
    });

    /// <summary>Calendar events (M10-03): a month with overlapping events, wide and narrow, the editor, and Today's line.</summary>
    [Fact(Explicit = true)]
    public void CalendarEvents() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var travel = planner.Areas.Create("Travel")!;
        var work = planner.Areas.Create("Work")!;
        foreach (var (title, first, last, area) in new[]
        {
            ("Prague", Today, Today.AddDays(3), travel.Id),
            ("Conference", Today.AddDays(-2), Today, work.Id),
            ("Dentist", Today.AddDays(1), Today.AddDays(1), (string?)null),
            ("Sabbatical planning week", Today.AddDays(-11), Today.AddDays(-5), null),
            ("Grandma's birthday", Today.AddDays(2), Today.AddDays(2), null),
            ("Book club", Today.AddDays(2), Today.AddDays(2), null),
            ("Picnic", Today.AddDays(2), Today.AddDays(2), null),
            ("Moving out", Today.AddDays(13), Today.AddDays(17), travel.Id),
        })
        {
            planner.Events.Add(new EventDraft(title, first, last, AreaId: area));
        }

        foreach (var (line, day) in new[] { ("Call the bank 9:00", Today), ("Pack the bag", Today), ("Water the plants", Today.AddDays(2)) })
        {
            var task = planner.Tasks.Add(ComposerParser.Parse(line, planner.Time.GetLocalNow().DateTime))!;
            planner.Tasks.Plan(task.Id, day);
        }

        var calendar = new CalendarViewModel(
            planner.Tasks, planner.Reminders, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, theme.AreaBrush, planner.Time,
            _ => { }, action => action(), events: planner.Events);
        calendar.Open(Today.AddDays(2));
        Save(new CalendarPage(calendar), folder, "calendar-events-wide", new Size(1100, 760));
        Save(new CalendarPage(calendar), folder, "calendar-events-narrow", new Size(720, 760));
        calendar.ShowCommand.Execute("week");
        Save(new CalendarPage(calendar), folder, "calendar-events-week", new Size(1100, 420));
        calendar.ShowCommand.Execute("month");

        calendar.OpenEvent(planner.Events.All().Single(item => item.Title == "Prague").Id);
        Save(new CalendarPage(calendar), folder, "calendar-events-editor", new Size(1100, 760));
        calendar.Editor!.DeleteCommand.Execute(null);
        Save(new CalendarPage(calendar), folder, "calendar-events-undo", new Size(1100, 760));
        calendar.UndoCommand.Execute(null);

        theme.Apply(planner.Settings.Appearance with { Mode = GoalMaker.Core.Settings.ThemeMode.Light });
        Save(new CalendarPage(calendar), folder, "calendar-events-light", new Size(1100, 760));

        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action(), () => { });
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action(), events: planner.Events, openEvent: _ => { });
        Save(new TodayPage(today), folder, "calendar-events-today", new Size(900, 520));
    });

    /// <summary>Adding from the calendar (M10-04): one day with the Task or Event switch, and three picked days with the bar asking.</summary>
    [Fact(Explicit = true)]
    public void CalendarAdding() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var travel = planner.Areas.Create("Travel")!;
        planner.Events.Add(new EventDraft("Conference", Today.AddDays(-2), Today, AreaId: travel.Id));
        planner.Events.Add(new EventDraft("Dentist", Today.AddDays(5), Today.AddDays(5)));
        foreach (var (line, day) in new[] { ("Call the bank 9:00", Today), ("Water the plants", Today.AddDays(2)) })
        {
            var task = planner.Tasks.Add(ComposerParser.Parse(line, planner.Time.GetLocalNow().DateTime))!;
            planner.Tasks.Plan(task.Id, day);
        }

        var calendar = new CalendarViewModel(
            planner.Tasks, planner.Reminders, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, theme.AreaBrush, planner.Time,
            _ => { }, action => action(), events: planner.Events);
        calendar.Open(Today.AddDays(3));
        calendar.Bar.Line = "Pack #trip";
        Save(new CalendarPage(calendar), folder, "calendar-bar-one-day", new Size(1100, 820));

        calendar.Bar.Line = string.Empty;
        calendar.PickRun(Today.AddDays(5));
        calendar.Bar.Line = "Prague";
        Save(new CalendarPage(calendar), folder, "calendar-picking", new Size(1100, 820));
        calendar.Bar.IsTask = true;
        calendar.Bar.Line = "Pack #trip";
        Save(new CalendarPage(calendar), folder, "calendar-picking-tasks", new Size(1100, 820));
    });

    // The Projects page on a board the size the owner's are heading for (LargeBoard, GM-121 and GM-122):
    // wide, normal and narrow, light and dark; the quick search finding items in every project; and the
    // list out over the board in a narrow window. A new page per look (docs/pitfalls.md).
    [Fact(Explicit = true)]
    public void ProjectsLargeBoard() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        LargeBoard.Fill(planner);
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var big = LargeBoard.Big(planner);
        planner.Settings.PinnedProjects = [.. planner.Projects.All().Where(project => project.Name is "Project 04" or "Project 07").Select(project => project.Id)];
        ProjectsViewModel Board()
        {
            var board = new ProjectsViewModel(
                planner.Projects, planner.Tasks, planner.Areas, planner.Tags, planner.Settings, strings, theme.AreaBrush, _ => { }, action => action(), planner.Time, _ => { });
            board.Select(big.Id);
            return board;
        }

        foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Light, GoalMaker.Core.Settings.ThemeMode.Dark })
        {
            theme.Apply(planner.Settings.Appearance with { Mode = mode });
            var name = mode.ToString().ToLowerInvariant();
            Save(new ProjectsPage(Board()), folder, $"projects-large-wide-{name}", new Size(1500, 860));
            Save(new ProjectsPage(Board()), folder, $"projects-large-normal-{name}", new Size(1100, 760));
            Save(new ProjectsPage(Board()), folder, $"projects-large-narrow-{name}", new Size(820, 760));

            var searching = Board();
            searching.BoardQuery = "sync crash is:open";
            planner.Time.Advance(TimeSpan.FromSeconds(1));
            Save(new ProjectsPage(searching), folder, $"projects-large-search-{name}", new Size(1100, 760));

            var chips = Board();
            chips.BoardQuery = "toast";
            chips.TypeChip = ProjectRules.Bug;
            chips.PriorityChip = ProjectRules.Urgent;
            planner.Time.Advance(TimeSpan.FromSeconds(1));
            Save(new ProjectsPage(chips), folder, $"projects-large-search-chips-{name}", new Size(1500, 860));

            var nothing = Board();
            nothing.SearchesEverywhere = false;
            nothing.BoardQuery = "nothing like this #release";
            planner.Time.Advance(TimeSpan.FromSeconds(1));
            Save(new ProjectsPage(nothing), folder, $"projects-large-nothing-found-{name}", new Size(1100, 760));

            var list = Board();
            list.PaneQuery = "project 1";
            planner.Time.Advance(TimeSpan.FromSeconds(1));
            Save(new ProjectsPage(list), folder, $"projects-large-find-project-{name}", new Size(1100, 760));

            var narrow = Board();
            var page = new ProjectsPage(narrow);
            Save(page, folder, $"projects-large-narrow-list-{name}-folded", new Size(820, 760));
            narrow.IsPaneOpen = true;
            Save(page, folder, $"projects-large-narrow-list-{name}", new Size(820, 760));
        }
    });

    [Fact(Explicit = true)]
    public void ProjectsPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var windows = new List<ProjectItemFormViewModel>();
        var projects = new ProjectsViewModel(
            planner.Projects, planner.Tasks, planner.Areas, planner.Tags, planner.Settings, strings, _ => null, _ => { }, action => action(), planner.Time, windows.Add);
        projects.NewCommand.Execute(null);
        projects.ProjectName = "GoalMaker";
        projects.ProjectDescription = "The planner on the phone and the PC.";
        projects.ProjectRepository = "https://github.com/owner/goalmaker";
        projects.ProjectFolder = @"F:\Code\GoalMaker";
        projects.SaveCommand.Execute(null);
        foreach (var (title, type) in new[]
        {
            ("Widgets for habits", ProjectRules.Idea),
            ("Share to GoalMaker", ProjectRules.Idea),
            ("The calendar view", ProjectRules.Task),
            ("Mini windows", ProjectRules.Task),
            ("The board drags nothing yet", ProjectRules.Bug),
        })
        {
            projects.NewItemType = type;
            projects.NewItemTitle = title;
            projects.AddItemCommand.Execute(null);
        }

        planner.Tasks.SetPriority(planner.Task("The board drags nothing yet").Id, ProjectRules.Urgent);
        planner.Tasks.SetBoardColumn(planner.Task("The calendar view").Id, ProjectRules.Doing);
        planner.Tasks.SetBoardColumn(planner.Task("Mini windows").Id, ProjectRules.Done);
        var shared = planner.Replica.Get("tasks", planner.Task("Share to GoalMaker").Id)!;
        shared["made_by"] = ProjectRules.Claude;
        planner.Replica.Put("tasks", shared);
        // An area, so the area and tag filter shows over the board.
        planner.Areas.FindOrCreate("Work");
        // A paused and a finished project, so the list shows every status's mark.
        planner.Projects.Add(new ProjectDraft("Relay") { Status = ProjectRules.Paused });
        planner.Projects.Add(new ProjectDraft("Treeline") { Status = ProjectRules.Finished });
        projects.Refresh();
        // Two items that left the board: one finished a month ago, one archived by hand, with the list open.
        foreach (var title in new[] { "Sign-in codes", "The first board" })
        {
            projects.NewItemTitle = title;
            projects.AddItemCommand.Execute(null);
            planner.Tasks.SetBoardColumn(planner.Task(title).Id, ProjectRules.Done);
        }

        var old = planner.Replica.Get("tasks", planner.Task("Sign-in codes").Id)!;
        old["completed_at"] = "2026-08-14T10:00:00.000000Z";
        planner.Replica.Put("tasks", old);
        planner.Tasks.SetBoardArchived(planner.Task("The first board").Id, true);
        projects.Refresh();
        // An idea let go of, which shows in Dropped, greyed out.
        projects.NewItemType = ProjectRules.Idea;
        projects.NewItemTitle = "Dark mode for the widget";
        projects.AddItemCommand.Execute(null);
        planner.Tasks.SetBoardColumn(planner.Task("Dark mode for the widget").Id, ProjectRules.Dropped);
        var done = projects.Columns.Single(column => column.Column == ProjectRules.Done);
        done.ToggleArchivedCommand.Execute(null);
        // The form suggested GM for GoalMaker, and the server numbered every item but the newest, as a
        // sync brings them back; the dropped idea has no id yet (docs/projects.md, "Item ids").
        var number = 0;
        foreach (var item in planner.Tasks.All().Where(task => task.ProjectId is not null && task.Title != "Dark mode for the widget").OrderBy(task => task.CreatedAt, StringComparer.Ordinal))
        {
            var row = planner.Replica.Get("tasks", item.Id)!;
            row["item_number"] = ++number;
            planner.Replica.Put("tasks", row);
        }

        // A card just finished, so the undo bar is on show.
        projects.Columns.Single(column => column.Column == ProjectRules.Todo).Items[0].MoveCommand.Execute(ProjectRules.Done);

        Save(new ProjectsPage(projects), folder, "projects", new Size(1340, 700));

        // Done and Dropped folded to their strips, so the other columns take the room.
        done.FoldCommand.Execute(null);
        projects.Columns.Single(column => column.Column == ProjectRules.Dropped).FoldCommand.Execute(null);
        Save(new ProjectsPage(projects), folder, "projects-folded", new Size(1100, 700));

        // The new item window, from Doing's plus, with a milestone to pick and one item already added.
        planner.Projects.AddMilestone(planner.Projects.All().Single(project => project.Name == "GoalMaker").Id, "M5");
        projects.Columns.Single(column => column.Column == ProjectRules.Doing).AddCommand.Execute(null);
        var form = windows[^1];
        form.AddAnother = true;
        form.Title = "Drag cards between columns";
        form.Create();
        form.ItemType = ProjectRules.Bug;
        form.Priority = ProjectRules.High;
        form.Title = "A card dropped on a folded column vanishes until the board is opened again";
        form.Deadline = new DateTime(2026, 9, 30);
        form.Notes = "Seen on Windows only.\n\n- fold Done\n- drop a card on its strip";
        var window = new ProjectItemWindow(form);
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        content.DataContext = form;
        content.Width = window.Width;
        Save(content, folder, "project-item-window", new Size(window.Width, 680));
        window.Close();

        // A new project: its name suggests the key its items will read by.
        projects.NewCommand.Execute(null);
        projects.ProjectName = "Jsi na tahu";
        Save(new ProjectsPage(projects), folder, "projects-new", new Size(1100, 700));
    });

    [Fact(Explicit = true)]
    public void ReviewPages() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Time.SetUtcNow(new DateTimeOffset(2026, 9, 21, 9, 0, 0, TimeSpan.Zero));
        var strings = new ResourceStrings(Application.Current);
        var weekStart = new DateOnly(2026, 9, 14);
        var area = planner.Areas.FindOrCreate("Work")!;
        for (var back = 0; back < 7; back++)
        {
            var day = weekStart.AddDays(back);
            for (var count = 0; count < (back % 3) + 1; count++)
            {
                var task = planner.Tasks.Add(ComposerParser.Parse($"Task {back}-{count}", planner.Time.GetLocalNow().DateTime))!;
                planner.Tasks.SetArea(task.Id, area.Id);
                planner.Tasks.SetDone(task.Id, true);
                if (planner.Replica.Get("tasks", task.Id) is { } row)
                {
                    row["completed_at"] = JsonValue.Create($"{day:yyyy-MM-dd}T18:00:00.000000Z");
                    planner.Replica.Queue("tasks", row);
                }

                planner.Time.Advance(TimeSpan.FromSeconds(1));
            }
        }

        var goal = planner.Goals.Add(new GoalDraft("Run 20 km", GoalHorizon.Week, weekStart, GoalRules.ModeNumber, Target: 20, Unit: "km"))!;
        planner.Goals.LogAmount(goal.Id, weekStart.AddDays(2), 12);
        var habit = planner.Habits.Add(new HabitDraft("Read before bed", weekStart.AddDays(-60)) { Emoji = "ðŸ“–" })!;
        for (var back = 0; back < 20; back++)
        {
            planner.Habits.CheckIn(habit.Id, new DateOnly(2026, 9, 20).AddDays(-back));
        }

        var left = planner.Tasks.Add(ComposerParser.Parse("Call the bank", planner.Time.GetLocalNow().DateTime))!;
        planner.Tasks.Plan(left.Id, weekStart.AddDays(3));
        using var theme = Theme(planner);
        var prompts = ContractResources.Prompts();
        var review = new ReviewViewModel(
            ReviewRules.Weekly,
            weekStart,
            planner.Reviews,
            planner.Tasks,
            planner.Areas,
            planner.Goals,
            planner.Habits,
            prompts,
            planner.Rituals,
            planner.Settings,
            strings,
            planner.Time,
            action => action());
        var page = new ReviewPage(review);
        Save(page, folder, "review-look-back", new Size(900, 900));

        review.NextCommand.Execute(null);
        Save(page, folder, "review-open-tasks", new Size(900, 520));
        review.NextCommand.Execute(null);
        Save(page, folder, "review-reflect", new Size(900, 760));
        review.NextCommand.Execute(null);
        review.SetMood(4);
        review.SetEnergy(3);
        Save(page, folder, "review-rate", new Size(900, 480));

        var list = new ReviewsViewModel(planner.Reviews, planner.Settings, strings, planner.Time, (_, _) => { }, action => action());
        Save(new ReviewsPage(list), folder, "reviews", new Size(900, 700));

        // A few weeks of ratings behind the current one, so the chart has a line to draw.
        foreach (var (back, mood, energy) in new[] { (4, 3, 2), (3, 4, 4), (2, 2, 3), (1, 5, 4) })
        {
            var past = planner.Reviews.Open(ReviewRules.Weekly, weekStart.AddDays(-7 * back))!;
            planner.Reviews.SetMood(past.Id, mood);
            planner.Reviews.SetEnergy(past.Id, energy);
        }

        var stats = new StatsViewModel(
            planner.Tasks, planner.Goals, planner.Habits, planner.Reviews, planner.Settings, strings, planner.Time, action => action());
        Save(new StatsPage(stats), folder, "stats", new Size(900, 1000));
    });

    [Fact(Explicit = true)]
    public void TallyPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.TallyOn = true;
        var strings = new ResourceStrings(Application.Current);
        var project = planner.Projects.Add(new ProjectDraft("GoalMaker"))!;
        var thesis = planner.Projects.Add(new ProjectDraft("Thesis"))!;
        var week = new DateOnly(2026, 9, 14);
        foreach (var (back, coding, video, social) in new[] { (0, 190, 35, 20), (1, 240, 60, 15), (2, 95, 120, 40), (3, 150, 20, 25), (4, 130, 45, 30) })
        {
            var day = week.AddDays(back);
            planner.TallyDay(day, TallyRules.Pc, "coding", coding, project.Id);
            planner.TallyDay(day, TallyRules.Pc, "study", coding / 3, thesis.Id);
            planner.TallyDay(day, TallyRules.Phone, "video", video);
            planner.TallyDay(day, TallyRules.Phone, "social", social);
            planner.TallyDay(day, TallyRules.Pc, "chat", 12);
        }

        for (var back = 1; back < 12; back++)
        {
            planner.TallyDay(week.AddDays(-7 * back), TallyRules.Pc, "coding", 300 + (back * 37 % 200));
            planner.TallyDay(week.AddDays(-7 * back), TallyRules.Phone, "video", 60 + (back * 53 % 120));
        }

        var chess = planner.Tally.AddCategory("Chess", "teal", "♟")!;
        planner.Tally.AddRule(new TallyRule(TallyRules.Title, "lichess", TallyRules.Any, chess.Id));
        planner.Tally.AddRule(new TallyRule(TallyRules.Folder, "GoalMaker", TallyRules.Windows, "coding", project.Id));
        using var theme = Theme(planner);
        var defaults = ContractResources.TallyDefaults();
        // This PC's own log for today, for the hours and the apps.
        var friday = week.AddDays(4);
        List<TallyStretch> local =
        [
            new(friday.ToDateTime(new TimeOnly(8, 30)), friday.ToDateTime(new TimeOnly(9, 45)), "code.exe", "Tally.cs - GoalMaker - Visual Studio Code", "coding"),
            new(friday.ToDateTime(new TimeOnly(9, 45)), friday.ToDateTime(new TimeOnly(10, 10)), "chrome.exe", "Lo-fi beats - YouTube - Google Chrome", "video"),
            new(friday.ToDateTime(new TimeOnly(10, 10)), friday.ToDateTime(new TimeOnly(10, 30)), "chrome.exe", "r/androiddev - Reddit - Google Chrome", "social"),
            new(friday.ToDateTime(new TimeOnly(11, 0)), friday.ToDateTime(new TimeOnly(12, 30)), "code.exe", "main.py - Thesis - Visual Studio Code", "study"),
            new(friday.ToDateTime(new TimeOnly(13, 0)), friday.ToDateTime(new TimeOnly(13, 40)), "slack.exe", "general - Slack", "chat"),
            new(friday.ToDateTime(new TimeOnly(13, 40)), friday.ToDateTime(new TimeOnly(14, 0)), "spotify.exe", "Spotify Premium", "music"),
            new(friday.ToDateTime(new TimeOnly(14, 0)), friday.ToDateTime(new TimeOnly(14, 35)), "chrome.exe", "Fall semester - IS MUNI - Google Chrome", TallyRules.Other),
            new(friday.ToDateTime(new TimeOnly(14, 35)), friday.ToDateTime(new TimeOnly(14, 55)), "notepad.exe", "groceries.txt - Notepad", TallyRules.Other),
            new(friday.ToDateTime(new TimeOnly(15, 0)), friday.ToDateTime(new TimeOnly(15, 12)), "chrome.exe", "Rooms - Booking.com - Google Chrome", TallyRules.Other),
        ];
        var tally = new TallyViewModel(
            planner.Tally, defaults, planner.Projects, planner.Settings, strings, planner.Time, theme.SwatchBrush,
            [.. ContractResources.Themes().AreaColors.Select(color => color.Id)], action => action(), stretches: (_, _) => local);
        tally.Apps[0].IsExpanded = true;
        tally.Apps[1].IsExpanded = true;
        var page = new TallyPage(tally);
        Save(page, folder, "tally-wide", new Size(1100, 2600));
        Save(new TallyPage(tally), folder, "tally-narrow", new Size(520, 3100));

        tally.ShowDay(week.AddDays(2));
        Save(new TallyPage(tally), folder, "tally-a-day-picked", new Size(1100, 1200));
        tally.ShowDay(week.AddDays(2));

        // Merging the owner's own category into a shipped one asks on the page first.
        tally.StartEditCategory(tally.Categories[0]);
        tally.MergeTarget = tally.MergeChoices.First(choice => choice.Id == "games");
        tally.AskMergeCommand.Execute(null);
        Save(new TallyPage(tally), folder, "tally-merge", new Size(852, 2700));
        tally.CancelCategoryCommand.Execute(null);

        tally.Choose(TallyRules.Phone);
        tally.AddRuleCommand.Execute(null);
        Save(new TallyPage(tally), folder, "tally-phone-and-a-new-rule", new Size(852, 1700));

        TallyLabels Labels(IReadOnlyList<TallyCategory> own) => new(defaults, own, strings, theme.SwatchBrush);
        var stats = new StatsViewModel(
            planner.Tasks, planner.Goals, planner.Habits, planner.Reviews, planner.Settings, strings, planner.Time, action => action(),
            planner.Wants, planner.Tally, Labels);
        Save(new StatsPage(stats), folder, "stats-tally", new Size(900, 1000));

        var review = new ReviewViewModel(
            ReviewRules.Weekly, week, planner.Reviews, planner.Tasks, planner.Areas, planner.Goals, planner.Habits, ContractResources.Prompts(),
            planner.Rituals, planner.Settings, strings, planner.Time, action => action(), planner.Tally, Labels);
        Save(new ReviewPage(review), folder, "review-look-back-tally", new Size(900, 900));
    });

    [Fact(Explicit = true)]
    public void LifeGoalsPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var cache = new SnapshotPictureFiles(files);
        var pictures = new LifeGoalPictures(planner.LifeGoals, cache, new SnapshotPictureCloud(), () => null, planner.Time, () => { });
        var car = planner.LifeGoals.Add(new LifeGoalDraft("Own an Audi R8", "Proof that the work paid off, and the sound of it on an empty road.", Today.AddYears(10)))!;
        pictures.Add(car.Id, Gradient(Colors.SteelBlue, Colors.OrangeRed), 1600, 900);
        pictures.Add(car.Id, Gradient(Colors.SeaGreen, Colors.Gold), 1600, 900);
        planner.LifeGoals.Add(new LifeGoalDraft("Run a marathon", "To know I can keep going when it is hard.", new DateOnly(2027, 5, 18)));
        var boat = planner.LifeGoals.Add(new LifeGoalDraft("Sail to Greece", "The sea"))!;
        planner.LifeGoals.Achieve(boat.Id);
        var page = new LifeGoalsViewModel(
            planner.LifeGoals, pictures, planner.Settings, strings, planner.Time, action => action(), _ => null, () => []);
        page.ToggleClosedCommand.Execute(null);
        Save(new LifeGoalsPage(page), folder, "life-goals", new Size(852, 1500));

        page.Open[0].EditCommand.Execute(null);
        Save(new LifeGoalsPage(page), folder, "life-goals-editor", new Size(852, 900));
        page.Editor.CancelCommand.Execute(null);
        page.Open[1].DeleteCommand.Execute(null);
        Save(new LifeGoalsPage(page), folder, "life-goals-delete", new Size(852, 600));
    });

    [Fact(Explicit = true)]
    public void QuotesPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var empty = new QuotesViewModel(planner.Quotes, strings, planner.Time, action => action());
        Save(new QuotesPage(empty), folder, "quotes-empty", new Size(852, 500));

        planner.Quotes.Add(new QuoteDraft("Free time is not wasted time", "A friend"));
        planner.Quotes.Add(new QuoteDraft("You do not rise to the level of your goals.\nYou fall to the level of your systems.", "James Clear"));
        var steps = planner.Quotes.Add(new QuoteDraft("Small steps, every day"))!;
        // Claude added the last one through the connector.
        var row = planner.Replica.Get("quotes", steps.Id)!;
        row["made_by"] = ProjectRules.Claude;
        planner.Replica.Put("quotes", row);
        var page = new QuotesViewModel(planner.Quotes, strings, planner.Time, action => action());
        Save(new QuotesPage(page), folder, "quotes", new Size(852, 1000));

        page.Cards[1].EditCommand.Execute(null);
        Save(new QuotesPage(page), folder, "quotes-editor", new Size(852, 700));
        page.Editor.CancelCommand.Execute(null);
        page.Cards[0].DeleteCommand.Execute(null);
        Save(new QuotesPage(page), folder, "quotes-delete", new Size(852, 500));
    });

    [Fact(Explicit = true)]
    public void WantsAndNeeds() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        planner.Wants.Add(new WantDraft("Kindle", "Reading at night", Price: 3290, PickedDays: 0));
        planner.Wants.Add(new WantDraft("Standing desk", "My back after long days", Price: 12990));
        planner.Wants.Add(new WantDraft("Winter tyres", string.Empty, Price: 12900, Kind: WantRules.Need, NeedBy: new DateOnly(2026, 10, 31)));
        planner.Wants.Add(new WantDraft("Coat", "The zip broke; size L", Price: 2490, Kind: WantRules.Need, NeedBy: Today.AddDays(-2)));
        var ink = planner.Wants.Add(new WantDraft("Printer ink", "HP 305, black", Kind: WantRules.Need))!;
        var batteries = planner.Wants.Add(new WantDraft("AA batteries", string.Empty, Price: 189, Kind: WantRules.Need))!;
        planner.Wants.Decide(batteries.Id, WantRules.Bought);
        var dropped = planner.Wants.Add(new WantDraft("Dish rack", string.Empty, Kind: WantRules.Need))!;
        planner.Wants.Decide(dropped.Id, WantRules.Dropped);

        // Claude added the ink through the connector.
        var row = planner.Replica.Get("wants", ink.Id)!;
        row["made_by"] = ProjectRules.Claude;
        planner.Replica.Put("wants", row);
        using var theme = Theme(planner);
        var size = new Size(852, 900);

        foreach (var (id, mode) in new[] { ("track", GoalMaker.Core.Settings.ThemeMode.Dark), ("electric", GoalMaker.Core.Settings.ThemeMode.Light) })
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = id, Mode = mode });
            var look = $"{id}-{mode}".ToLowerInvariant();
            var page = new WantsViewModel(planner.Wants, planner.Settings, strings, planner.Time, action => action());
            page.IsWantsTab = true;
            Save(new WantsPage(page), folder, $"wants-tab-{look}", size);

            page.IsNeedsTab = true;
            page.ToggleNeedsDoneCommand.Execute(null);
            page.NeedRows[2].ToggleCommand.Execute(null);
            Save(new WantsPage(page), folder, $"needs-tab-{look}", size);

            page.AddCommand.Execute(null);
            page.DraftTitle = "Running socks";
            page.DraftPrice = "390";
            page.DraftNeedBy = Today.AddDays(5).ToDateTime(TimeOnly.MinValue);
            Save(new WantsPage(page), folder, $"needs-add-{look}", size);
        }
    });

    // A made-up photo: a soft diagonal from one color to another, as a JPEG.
    private static byte[] Gradient(Color from, Color to)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new LinearGradientBrush(from, to, 30), null, new Rect(0, 0, 800, 450));
        }

        var bitmap = new RenderTargetBitmap(800, 450, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new JpegBitmapEncoder { QualityLevel = 85 };
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private sealed class SnapshotPictureFiles(Dictionary<string, byte[]> files) : IPictureFiles
    {
        public bool Has(string id) => files.ContainsKey(id);

        public byte[]? Read(string id) => files.GetValueOrDefault(id);

        public void Write(string id, byte[] bytes, bool pending) => files[id] = bytes;

        public void Delete(string id) => files.Remove(id);

        public IReadOnlySet<string> Ids() => files.Keys.ToHashSet();

        public IReadOnlySet<string> Pending() => new HashSet<string>();

        public void Uploaded(string id)
        {
        }
    }

    private sealed class SnapshotPictureCloud : IPictureCloud
    {
        public Task UploadAsync(string owner, string id, byte[] bytes, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<byte[]?> DownloadAsync(string owner, string id, CancellationToken cancellationToken) => Task.FromResult<byte[]?>(null);

        public Task RemoveAsync(string owner, string id, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact(Explicit = true)]
    public void PlacesPage_() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.PinnedPlaces = ["today", "tomorrow", "inbox", "projects"];
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "Call the bank", Today);
        Add(planner, "Stretch", Today);
        planner.Tasks.SetDone(planner.Task("Stretch").Id, true);
        Add(planner, "Pack gym bag", Today.AddDays(1));
        Add(planner, "Read about sourdough", null);
        Add(planner, "Book the dentist", null);
        var read = planner.Habits.Add(new HabitDraft("Read", Today))!;
        planner.Habits.Add(new HabitDraft("Water", Today) { Measure = HabitRules.Count, Target = 8, Unit = "glasses" });
        planner.Habits.CheckIn(read.Id, Today);
        planner.Goals.Add(new GoalDraft("Book the race", GoalHorizon.Week, new DateOnly(2026, 9, 14)));
        planner.Wants.Add(new WantDraft("Kindle", "Reading at night", PickedDays: 0));
        planner.TallyDay(Today, TallyRules.Pc, "coding", 150);
        planner.TallyDay(Today, TallyRules.Phone, "video", 45);
        planner.TallyDay(Today, TallyRules.Pc, "chat", 20);
        var letter = planner.Reviews.Open(ReviewRules.Weekly, new DateOnly(2026, 9, 7))!;
        planner.Reviews.SetSummary(letter.Id, "# Your week\nA steady one.");
        using var theme = Theme(planner);
        var defaults = ContractResources.TallyDefaults();
        var places = new PlacesViewModel(planner.Settings, strings);
        var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action());
        var hub = new PlacesHubViewModel(
            places, planner.Tasks, habits, planner.Habits, planner.Goals, planner.LifeGoals, planner.Quotes, planner.Reviews, planner.Wants, planner.Tally,
            own => new TallyLabels(defaults, own, strings, theme.SwatchBrush), planner.Settings, strings, planner.Time, action => action());
        Save(new PlacesPage(hub), folder, "places-wide", new Size(1100, 760));
        Save(new PlacesPage(hub), folder, "places-narrow", new Size(520, 1100));

        hub.ToggleEditingCommand.Execute(null);
        hub.Tiles.First(tile => tile.Id == "stats").ActivateCommand.Execute(null);
        Save(new PlacesPage(hub), folder, "places-edit", new Size(1100, 760));
    });

    // Controls made under one theme take the next theme's accent (in a window, where resource changes
    // reach them): Electric's toggles once stayed Track's lime.
    [Fact(Explicit = true)]
    public void ControlsFollowAThemeSwitch() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        planner.Settings.Appearance = Appearance.Default with { Mode = GoalMaker.Core.Settings.ThemeMode.Dark };
        using var theme = Theme(planner);
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(new RadioButton { IsChecked = true, Content = "Radio", Margin = new Thickness(8) });
        panel.Children.Add(new Wpf.Ui.Controls.ToggleSwitch { IsChecked = true, Margin = new Thickness(8) });
        panel.Children.Add(new CheckBox { IsChecked = true, Content = "Check", Margin = new Thickness(8) });
        panel.Children.Add(new Wpf.Ui.Controls.Button { Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, Content = "Plan tomorrow", Margin = new Thickness(8) });
        var page = OnPage(panel);
        var window = new Window { Content = page, Width = 560, Height = 140, Left = -4000, Top = 100, ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        window.Show();
        void Shot(string name)
        {
            Settle();
            page.UpdateLayout();
            Settle();
            var bitmap = new RenderTargetBitmap((int)page.ActualWidth, (int)page.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(page);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
        }

        Shot("theme-switch-1-track");
        theme.Apply(planner.Settings.Appearance with { ThemeId = "electric" });
        Shot("theme-switch-2-electric");
        theme.Apply(planner.Settings.Appearance with { ThemeId = "sunrise", Mode = GoalMaker.Core.Settings.ThemeMode.Light });
        Shot("theme-switch-3-sunrise-light");
        window.Close();
    });

    // The mark on the Settings item when the last check found an update, in each theme and mode,
    // then a problem alone and no mark for comparison, and the accent row in the updates card.
    [Fact(Explicit = true)]
    public void UpdateMarkInEveryTheme() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        using var theme = Theme(planner);
        var updates = new TestUpdates();
        var problems = new ProblemLog(planner.Time);
        var auth = new SnapshotAuth();
        var watch = new SignInWatch(auth, planner.Settings, () => DateTimeOffset.Now);
        var shell = new ShellViewModel(
            auth, new SignInViewModel(auth, watch, strings, devBackend: null), new NoticeBoard(problems, updates.Service), strings, action => action());

        void Sidebar(string name)
        {
            var navigation = new Wpf.Ui.Controls.NavigationView
            {
                PaneDisplayMode = Wpf.Ui.Controls.NavigationViewPaneDisplayMode.Left,
                OpenPaneLength = 240,
                IsBackButtonVisible = Wpf.Ui.Controls.NavigationViewBackButtonVisible.Collapsed,
                IsPaneToggleVisible = false,
            };
            Wpf.Ui.Controls.NavigationViewItem Item(string key, Wpf.Ui.Controls.SymbolRegular symbol) => new()
            {
                Content = Application.Current.FindResource(key),
                Icon = new Wpf.Ui.Controls.SymbolIcon { Symbol = symbol },
            };
            navigation.MenuItems.Add(Item("Nav.Today", Wpf.Ui.Controls.SymbolRegular.CalendarToday24));
            navigation.MenuItems.Add(Item("Nav.Inbox", Wpf.Ui.Controls.SymbolRegular.MailInbox24));
            var settings = Item("Nav.Settings", Wpf.Ui.Controls.SymbolRegular.Settings24);
            settings.InfoBadge = new Wpf.Ui.Controls.InfoBadge { Style = (Style)Application.Current.FindResource("GM.SettingsMark") };
            navigation.FooterMenuItems.Add(settings);
            var root = new Grid { Children = { navigation } };
            root.SetResourceReference(Panel.BackgroundProperty, "GM.BackgroundBrush");
            var window = new Window
            {
                Content = root,
                DataContext = shell,
                Width = 900,
                Height = 240,
                Left = -4000,
                Top = 100,
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
            };
            window.Show();
            navigation.IsPaneOpen = true;
            // The pane slides open; let it finish before the picture is taken.
            for (var tick = 0; tick < 40; tick++)
            {
                Settle();
                Thread.Sleep(15);
            }

            root.UpdateLayout();
            Settle();
            var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(folder, name + ".png")))
            {
                encoder.Save(file);
            }

            window.Close();
        }

        updates.Service.CheckAsync(CancellationToken.None).GetAwaiter().GetResult();
        Assert.True(shell.HasUpdate);
        foreach (var option in ContractResources.Themes().Themes)
        {
            foreach (var mode in new[] { GoalMaker.Core.Settings.ThemeMode.Dark, GoalMaker.Core.Settings.ThemeMode.Light })
            {
                theme.Apply(planner.Settings.Appearance with { ThemeId = option.Id, Mode = mode });
                Sidebar($"update-mark-{option.Id}-{mode.ToString().ToLowerInvariant()}");
            }
        }

        theme.Apply(planner.Settings.Appearance with { ThemeId = "track", Mode = GoalMaker.Core.Settings.ThemeMode.Dark });
        var page = SettingsViewModelTests.Build(planner, strings, updates.Service, "https://example.com/releases/latest", _ => { });
        page.CheckForUpdatesCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        var connector = new ConnectorViewModel(new SnapshotLinks(), "https://example.supabase.co", strings, _ => { });
        var sections = new SettingsSectionsViewModel(() => { });
        var areas = new AreasViewModel(planner.Areas, planner.Tags, strings, theme.AreaBrush, action => action());
        Save(new SettingsPage(page, connector, new ProblemsViewModel(problems, strings, action => action()), new SettingsNoticesViewModel(new NoticeBoard(problems, updates.Service), strings, action => action()), sections, areas), folder, "update-mark-settings-page", new Size(852, 4200));

        // A sync problem beside the update: both icons on the item, and both lines in the banner.
        problems.Report(ProblemRules.Sync, "23502: null value in column \"priority\"");
        Sidebar("update-mark-both-track-dark");
        var notices = new SettingsNoticesViewModel(new NoticeBoard(problems, updates.Service), strings, action => action());
        Save(new SettingsPage(page, connector, new ProblemsViewModel(problems, strings, action => action()), notices, sections, areas), folder, "notices-settings-page", new Size(852, 900));
        problems.Clear(ProblemRules.Sync);

        updates.Latest = "1.0.0";
        updates.Service.CheckAsync(CancellationToken.None).GetAwaiter().GetResult();
        problems.Report(ProblemRules.Sync, null);
        Sidebar("update-mark-problem-only-track-dark");
        problems.Clear(ProblemRules.Sync);
        Sidebar("update-mark-none-track-dark");
    });

    // Settings on the settings kit, in Track and Electric, dark and light: the top of the page, the
    // middle of the jump hint after opening with an update waiting (the mark lands on Updates), and
    // the whole page; then Track dark on a narrow window, where the section list becomes chips. The
    // page sits in a window far off the screen that never takes focus, so it loads and animates.
    [Fact(Explicit = true)]
    public void SettingsOnTheKit() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        foreach (var (name, emoji, color) in new[] { ("Health", "🏃", "blue"), ("Work", "💼", "violet"), ("Home", "🏠", "blue"), ("School", "", "violet") })
        {
            var area = planner.Areas.Create(name)!;
            planner.Areas.Recolor(area.Id, color);
            if (emoji.Length > 0)
            {
                planner.Areas.SetEmoji(area.Id, emoji);
            }
        }

        foreach (var tag in new[] { "errand", "deep-work", "call" })
        {
            planner.Tags.FindOrCreate(tag);
        }

        // The hints play whatever Windows' animation setting is.
        planner.Settings.Appearance = planner.Settings.Appearance with { ReduceMotion = GoalMaker.Core.Settings.ReduceMotion.Off };
        planner.Settings.PlanTomorrowReminder = new TimeOnly(20, 30);
        using var theme = Theme(planner);
        var problems = new ProblemLog(planner.Time);
        var connector = new ConnectorViewModel(new SnapshotLinks(), "https://example.supabase.co", strings, _ => { });

        SettingsPage Page(bool updateWaiting)
        {
            var updates = new TestUpdates();
            if (updateWaiting)
            {
                updates.Service.CheckAsync(CancellationToken.None).GetAwaiter().GetResult();
            }

            var settings = SettingsViewModelTests.Build(planner, strings, updates.Service, "https://example.com/releases/latest", _ => { });
            var areas = new AreasViewModel(planner.Areas, planner.Tags, strings, theme.AreaBrush, action => action());
            return new SettingsPage(settings, connector, new ProblemsViewModel(problems, strings, action => action()), new SettingsNoticesViewModel(new NoticeBoard(problems, updates.Service), strings, action => action()), new SettingsSectionsViewModel(() => { }), areas);
        }

        foreach (var (id, mode) in new[]
        {
            ("track", GoalMaker.Core.Settings.ThemeMode.Dark),
            ("track", GoalMaker.Core.Settings.ThemeMode.Light),
            ("electric", GoalMaker.Core.Settings.ThemeMode.Dark),
            ("electric", GoalMaker.Core.Settings.ThemeMode.Light),
        })
        {
            planner.Settings.Appearance = planner.Settings.Appearance with { ThemeId = id, Mode = mode };
            theme.Apply(planner.Settings.Appearance);
            var name = $"settings-kit-{id}-{mode.ToString().ToLowerInvariant()}";
            var top = Page(updateWaiting: false);
            Hosted(top, folder, $"{name}-top", new Size(1100, 760), TimeSpan.FromMilliseconds(300));
            // The section being read is marked in the list.
            Assert.Equal([SettingsSectionsViewModel.Account], top.KitPage.NavItems.Where(item => item.IsCurrent).Select(item => item.Id));

            // The jump lands within 450 ms, then the card rises for 150 ms and holds for 350 ms.
            var jumped = Page(updateWaiting: true);
            Hosted(jumped, folder, $"{name}-jump-updates", new Size(1100, 760), TimeSpan.FromMilliseconds(720));
            Assert.Equal(SettingsSectionsViewModel.Updates, jumped.KitPage.CurrentSectionId);

            // Scrolled by hand to the middle and the end: the scroll hint rises 150 ms after the page stops.
            Hosted(Page(updateWaiting: false), folder, $"{name}-middle", new Size(1100, 760), TimeSpan.FromMilliseconds(330), page => Scroll(page, 1450));
            Hosted(Page(updateWaiting: false), folder, $"{name}-lower", new Size(1100, 760), TimeSpan.FromMilliseconds(330), page => Scroll(page, 2350));
        }

        planner.Settings.Appearance = planner.Settings.Appearance with { ThemeId = "track", Mode = GoalMaker.Core.Settings.ThemeMode.Dark };
        theme.Apply(planner.Settings.Appearance);
        var narrow = Page(updateWaiting: false);
        Hosted(narrow, folder, "settings-kit-track-dark-narrow", new Size(640, 760), TimeSpan.FromMilliseconds(300));
        Assert.Equal(DotNetLib.Tray.SettingsNavMode.Chips, narrow.KitPage.NavigationMode);
    });

    // Scrolls the kit page's content, as the wheel does.
    private static void Scroll(SettingsPage page, double offset)
    {
        static IEnumerable<DependencyObject> Below(DependencyObject parent)
        {
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                var child = VisualTreeHelper.GetChild(parent, index);
                yield return child;
                foreach (var deeper in Below(child))
                {
                    yield return deeper;
                }
            }
        }

        Below(page.KitPage).OfType<ScrollViewer>().First(viewer => viewer.Name == "PART_ScrollViewer").ScrollToVerticalOffset(offset);
    }

    // Shows the page in a window far off the screen that never takes focus or a taskbar button, lets
    // it load, does what <paramref name="start"/> asks, lets it animate for a while, and writes what it shows.
    private static void Hosted(SettingsPage page, string folder, string name, Size size, TimeSpan wait, Action<SettingsPage>? start = null)
    {
        // A Page only lives in a Window or a Frame.
        var root = page;
        var window = new Window
        {
            Content = page,
            Width = size.Width,
            Height = size.Height,
            Left = -6000,
            Top = 100,
            ShowActivated = false,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
        };
        window.Show();
        void Run(TimeSpan time)
        {
            var until = DateTime.UtcNow + time;
            while (DateTime.UtcNow < until)
            {
                Settle();
                Thread.Sleep(10);
            }
        }

        if (start is not null)
        {
            Run(TimeSpan.FromMilliseconds(250));
            start(page);
        }

        Run(wait);
        root.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var file = File.Create(Path.Combine(folder, name + ".png")))
        {
            encoder.Save(file);
        }

        window.Close();
    }

    [Fact(Explicit = true)]
    public void MiniWindowsInEveryTheme() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        var strings = new ResourceStrings(Application.Current);
        Add(planner, "File the receipts", Today.AddDays(-1));
        Add(planner, "Stretch !", Today);
        Add(planner, "Call the bank 17:00", Today);
        Add(planner, "Buy milk @Home", Today);
        planner.Habits.Add(new HabitDraft("Read before bed", Today.AddDays(-40)) { Emoji = "ðŸ“–" });
        var water = planner.Habits.Add(new HabitDraft("Drink water", Today.AddDays(-40)) { Measure = HabitRules.Count, Target = 8, Unit = "glasses" })!;
        planner.Habits.CheckIn(water.Id, Today, 5);
        planner.Habits.Add(new HabitDraft("Walk 30 minutes", Today.AddDays(-40)) { Cadence = HabitRules.PerWeek, Times = 3 });
        using var theme = Theme(planner);

        var composer = new ComposerViewModel(
            planner.Tasks, planner.Areas, planner.Tags, planner.Projects, planner.Settings, strings, planner.Time, theme.AreaBrush, day => day, action => action());
        var today = new ListViewModel(
            ListKind.Today, planner.Tasks, planner.Areas, composer, planner.Sync, planner.Settings, strings, planner.Time,
            theme.AreaBrush, () => true, planner.Tick, action => action());
        var habits = new HabitsViewModel(
            planner.Habits, planner.Goals, planner.Settings, strings, planner.Time, () => true, action => action());

        // Each theme, in the mode the design spec gives it, so the pair can be compared side by side.
        foreach (var option in ContractResources.Themes().Themes)
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = option.Id });
            foreach (var (page, viewModel) in new (MiniPage, object)[] { (MiniPage.Today, today), (MiniPage.Habits, habits) })
            {
                var content = MiniWindowContent.For(page, today, habits);
                Assert.Same(viewModel, content.ViewModel);
                Save(Mini(content, strings), folder, $"mini-{content.Name}-{option.Id}", MiniWindow.DefaultSize);
            }
        }
    });

    // A mini window's content as the window lays it out, without opening a window on the desktop.
    private static Border Mini(MiniWindowContent content, IStrings strings)
    {
        var host = new ContentControl
        {
            Content = content.ViewModel,
            Focusable = false,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };
        host.SetResourceReference(ContentControl.ContentTemplateProperty, content.TemplateKey);
        var title = new TextBlock { Text = strings.Get($"Mini.{content.Page}"), Margin = new Thickness(12, 8, 8, 8), FontSize = 13 };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "GM.BodyStrongFont");
        var bar = new Border { Child = title, BorderThickness = new Thickness(0, 0, 0, 1) };
        bar.SetResourceReference(Border.BackgroundProperty, "GM.SurfaceBrush");
        bar.SetResourceReference(Border.BorderBrushProperty, "GM.OutlineBrush");
        var layout = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(bar, Dock.Top);
        layout.Children.Add(bar);
        layout.Children.Add(host);
        var frame = new Border { Child = layout, BorderThickness = new Thickness(1) };
        frame.SetResourceReference(Border.BackgroundProperty, "GM.BackgroundBrush");
        frame.SetResourceReference(Border.BorderBrushProperty, "GM.OutlineBrush");
        return frame;
    }

    // Notes with italic words in each theme, at twice the size, to check the space after an italic word.
    [Fact(Explicit = true)]
    public void NotesWithItalicInEveryTheme() => OnUiThread(folder =>
    {
        using var planner = new TestPlanner();
        using var theme = Theme(planner);
        foreach (var option in ContractResources.Themes().Themes)
        {
            theme.Apply(planner.Settings.Appearance with { ThemeId = option.Id, Mode = GoalMaker.Core.Settings.ThemeMode.Light });
            var notes = new Controls.MarkdownView
            {
                Markdown = "The bank call moved *four* times.\nIt is **really** late, *really* late.\nEnds on *four*\n- Moved *four*, then (*four*) and *four*.",
            };
            notes.SetResourceReference(TextElement.FontFamilyProperty, "GM.BodyFont");
            notes.SetResourceReference(TextElement.ForegroundProperty, "GM.TextBrush");
            TextElement.SetFontSize(notes, 15);
            var page = OnPage(notes);
            page.LayoutTransform = new ScaleTransform(2, 2);
            Save(page, folder, $"notes-italic-{option.Id}", new Size(760, 260));
        }
    });

    [Fact(Explicit = true)]
    public void LogoInEveryTheme() => OnUiThread(folder =>
    {
        var tokens = ContractResources.Themes();
        var mark = ContractResources.Logo();
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.White };
        foreach (var theme in tokens.Themes)
        {
            strip.Children.Add(new Image { Source = Controls.GoalMakerLogo.Render(mark, theme.Logo, 128), Width = 128, Height = 128, Margin = new Thickness(8) });
        }

        Save(strip, folder, "logo-every-theme", new Size(4 * 144, 144));
    });

    private static ThemeApplier Theme(TestPlanner planner)
    {
        var theme = new ThemeApplier(ContractResources.Themes(), Application.Current.Resources, ContractResources.Logo());
        theme.Apply(planner.Settings.Appearance);
        return theme;
    }

    // A control on the theme's page background, as it sits in the app, instead of on nothing.
    private static Border OnPage(FrameworkElement control)
    {
        var page = new Border { Padding = new Thickness(16), Child = control };
        page.SetResourceReference(Border.BackgroundProperty, "GM.BackgroundBrush");
        return page;
    }

    // Lays the page out at the main window's content size, or the given one, and writes it as a PNG.
    private static void Save(FrameworkElement page, string folder, string name, Size? area = null)
    {
        var size = area ?? new Size(852, 672);
        page.Measure(size);
        page.Arrange(new Rect(size));
        Settle();
        page.UpdateLayout();
        Settle();
        var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(page);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
    }

    // Lets bindings, templates and layout finish what they queued.
    private static void Settle()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private sealed class Unarmed : IReminderScheduler
    {
        public void ArmAt(DateTime at)
        {
        }

        public void Cancel()
        {
        }
    }

    // A few changes by the owner and by Claude, one of them undone, for the Activity page.
    private sealed class SnapshotLog : IActivityLog
    {
        public Task<IReadOnlyList<ActivityEntry>> RecentAsync(int limit = 60, CancellationToken cancellationToken = default)
        {
            var at = new DateTimeOffset(2026, 9, 19, 9, 0, 0, TimeSpan.Zero);
            JsonObject Task(string title, string status, string? day) =>
                new() { ["title"] = title, ["status"] = status, ["planned_date"] = day };
            return System.Threading.Tasks.Task.FromResult<IReadOnlyList<ActivityEntry>>(
            [
                new(6, "tasks", "a", "update", "claude", Task("Call the bank", "open", "2026-09-19"), Task("Call the bank", "open", "2026-09-21"), at.AddMinutes(50), null),
                new(5, "tasks", "b", "update", "owner", Task("Water the plants", "open", "2026-09-19"), Task("Water the plants", "done", "2026-09-19"), at.AddMinutes(40), null),
                new(4, "areas", "c", "update", "owner", new JsonObject { ["name"] = "Garden", ["archived_at"] = null }, new JsonObject { ["name"] = "Garden", ["archived_at"] = "2026-09-19T09:30:00+00:00" }, at.AddMinutes(30), null),
                new(3, "tasks", "d", "create", "claude", null, Task("Book the dentist", "open", "2026-09-19"), at.AddMinutes(20), at.AddMinutes(25)),
                new(2, "reviews", "e", "create", "claude", null, new JsonObject { ["kind"] = "weekly" }, at.AddMinutes(10), null),
                new(1, "tasks", "a", "create", "owner", null, Task("Call the bank", "open", "2026-09-19"), at, null),
            ]);
        }

        public Task<UndoOutcome> UndoAsync(long entryId, CancellationToken cancellationToken = default) =>
            System.Threading.Tasks.Task.FromResult(UndoOutcome.Undone);
    }

    // One link, made and used earlier, for the connector card.
    private sealed class SnapshotLinks : IConnectorLinks
    {
        private readonly List<ConnectorLink> links = [];

        public Task<IReadOnlyList<ConnectorLink>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ConnectorLink>>([.. links]);

        public Task<string> CreateAsync(CancellationToken cancellationToken = default)
        {
            var at = new DateTimeOffset(2026, 9, 19, 9, 0, 0, TimeSpan.Zero);
            links.Add(new ConnectorLink("link", at, at.AddMinutes(12), null));
            return Task.FromResult("Mz3dKq0pX8vYt2LwR5nS7cJ1hG4fB6eA9uD0iO_-kPq");
        }

        public Task RevokeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    // Answers at once, or never once Waiting is set, so the thinking row shows.
    private sealed class SnapshotAssistant : IAssistantClient
    {
        public bool Waiting { get; set; }

        public Task<AssistantReply> SendAsync(IReadOnlyList<AssistantMessage> messages, CancellationToken cancellationToken = default) =>
            Waiting
                ? new TaskCompletionSource<AssistantReply>().Task
                : Task.FromResult<AssistantReply>(new AssistantReply.Answer(messages.Count == 1
                    ? "Added Call the bank for tomorrow at 9:00."
                    : "Two tasks today: Call the bank at 17:00 and Buy milk."));
    }

    private sealed class SnapshotAuth : IAuthGateway
    {
        public event EventHandler<AuthSession>? SessionChanged
        {
            add { }
            remove { }
        }

        public AuthSession Session { get; } = new AuthSession.SignedIn(TestPlanner.Owner, "me@example.com");

        public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<AuthResult> SendCodeAsync(EmailAddress email, CancellationToken cancellationToken) =>
            Task.FromResult<AuthResult>(new AuthResult.Success());

        public Task<AuthResult> VerifyCodeAsync(EmailAddress email, SignInCode code, CancellationToken cancellationToken) =>
            Task.FromResult<AuthResult>(new AuthResult.Success());

        public Task SignOutAsync() => Task.CompletedTask;

        public Task<SessionRenewal> RenewAsync(CancellationToken cancellationToken) => Task.FromResult(SessionRenewal.Renewed);

        public Task EndSessionAsync() => Task.CompletedTask;
    }

    // WPF needs one STA thread with an Application holding the app's resources; nothing is shown.
    private static void OnUiThread(Action<string> render)
    {
        var folder = Environment.GetEnvironmentVariable("GOALMAKER_SNAPSHOTS") is { Length: > 0 } configured
            ? configured
            : Path.Combine(Path.GetTempPath(), "goalmaker-snapshots");
        Directory.CreateDirectory(folder);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                // The same dictionaries in the same order as App.xaml.cs.
                AppResources.Merge(app.Resources);

                render(folder);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException("Rendering failed", failure);
        }
    }
}
