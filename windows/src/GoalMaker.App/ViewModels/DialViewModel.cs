using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalMaker.App.Localization;
using GoalMaker.App.Shell;
using GoalMaker.Core.Planning;
using GoalMaker.Core.Settings;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// The Day Dial (docs/day-dial.md): one face at a time, today or tomorrow, with everything the ring,
/// the tray and the habit buttons show, and every change the owner can make there, each with an undo.
/// </summary>
public sealed partial class DialViewModel : ObservableObject, IDisposable
{
    /// <summary>How many changes Ctrl+Z can walk back.</summary>
    private const int UndoDepth = 50;

    private static readonly TimeSpan UndoShownFor = TimeSpan.FromSeconds(8);
    private readonly TaskList tasks;
    private readonly AreaList areas;
    private readonly HabitsViewModel habitsPage;
    private readonly EventList events;
    private readonly ISettingsStore settings;
    private readonly IStrings strings;
    private readonly Func<string, Brush?> areaBrush;
    private readonly TimeProvider time;
    private readonly TickSound tick;
    private readonly Action<string> openTask;
    private readonly Action openPlan;
    private readonly Action<Action> runOnUi;
    private readonly DialActions actions;
    private readonly List<(string Text, Action Undo)> undos = [];
    private readonly ITimer clock;
    private ITimer? undoShown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsToday))]
    private bool isTomorrow;

    [ObservableProperty]
    private IReadOnlyList<DialTaskViewModel> blocks = [];

    [ObservableProperty]
    private IReadOnlyList<DialTaskViewModel> tray = [];

    [ObservableProperty]
    private IReadOnlyList<HabitRowViewModel> habits = [];

    [ObservableProperty]
    private string dayTitle = string.Empty;

    [ObservableProperty]
    private string loadText = string.Empty;

    [ObservableProperty]
    private bool isOver;

    [ObservableProperty]
    private string notesText = string.Empty;

    [ObservableProperty]
    private string eventsText = string.Empty;

    [ObservableProperty]
    private string? selectedId;

    [ObservableProperty]
    private string undoText = string.Empty;

    [ObservableProperty]
    private bool hasUndo;

    [ObservableProperty]
    private bool isPreviewing;

    public DialViewModel(
        TaskList tasks,
        AreaList areas,
        HabitList habitList,
        HabitsViewModel habitsPage,
        EventList events,
        ISettingsStore settings,
        IStrings strings,
        Func<string, Brush?> areaBrush,
        TimeProvider time,
        TickSound tick,
        Action<Action> runOnUi,
        Action<string> openTask,
        Action openPlan)
    {
        this.tasks = tasks;
        this.areas = areas;
        this.habitsPage = habitsPage;
        this.events = events;
        this.settings = settings;
        this.strings = strings;
        this.areaBrush = areaBrush;
        this.time = time;
        this.tick = tick;
        this.runOnUi = runOnUi;
        this.openTask = openTask;
        this.openPlan = openPlan;
        actions = new DialActions(
            tasks,
            Today,
            () => settings.DayStartHour,
            () => DialRules.Sleep(settings.Dial.Wake, settings.Dial.Bed, settings.DayStartHour).Wake,
            () => settings.Dial.MakeRoom);
        tasks.Changed += (_, _) => runOnUi(Refresh);
        areas.Changed += (_, _) => runOnUi(Refresh);
        habitList.Changed += (_, _) => runOnUi(Refresh);
        events.Changed += (_, _) => runOnUi(Refresh);
        clock = time.CreateTimer(_ => runOnUi(Tick), null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        Refresh();
    }

    /// <summary>Raised when the face changed and the ring has to be drawn again.</summary>
    public event EventHandler? FaceChanged;

    /// <summary>Raised when a task was just ticked, for the burst.</summary>
    public event EventHandler? Celebrate;

    /// <summary>The other face. Only choosing it does anything: a radio button also writes false as it lets go.</summary>
    public bool IsToday
    {
        get => !IsTomorrow;
        set
        {
            if (value)
            {
                IsTomorrow = false;
            }
        }
    }

    public int StartHour => settings.DayStartHour;

    public int Step => settings.Dial.Snap;

    public int Wake { get; private set; }

    public int Bed { get; private set; }

    /// <summary>The time now as a day minute, only meaningful on today's face.</summary>
    public int Now { get; private set; }

    /// <summary>The time looked at: now, or where the hand was dragged to.</summary>
    public int ViewMinute => preview ?? Now;

    private int? preview;

    public IReadOnlyList<(int Start, int End)> Booked { get; private set; } = [];

    public DateOnly Day => IsTomorrow ? Today().AddDays(1) : Today();

    public void Dispose()
    {
        clock.Dispose();
        undoShown?.Dispose();
    }

    public void Refresh()
    {
        var today = Today();
        var day = Day;
        var hour = StartHour;
        var options = settings.Dial;
        (Wake, Bed) = DialRules.Sleep(options.Wake, options.Bed, hour);
        Now = DialRules.DayMinute(TimeOnly.FromDateTime(time.GetLocalNow().DateTime), hour);
        var face = DialFace.Of(tasks.All(), day, today, hour);
        var lanes = DialRules.Lanes(face.Blocks.Select(entry => entry.ToBlock()));
        var colours = areas.All().ToDictionary(area => area.Id, area => area.ColorId, StringComparer.Ordinal);
        DialTaskViewModel Shown(DialEntry entry)
        {
            var colour = entry.Task.AreaId is { } areaId && colours.TryGetValue(areaId, out var colorId) ? areaBrush(colorId) : null;
            var lane = lanes.TryGetValue(entry.Id, out var found) ? found : new DialLane(0, 1);
            var span = entry.Start is { } start ? Range(start, entry.Length) : string.Empty;
            var length = ViewModels.LengthText.Of(entry.Length, strings);
            var marks = new List<string>();
            if (entry.IsDone)
            {
                marks.Add(strings.Get("Dial.Done"));
            }

            if (entry.Task.TopPriority)
            {
                marks.Add(strings.Get("Dial.Top"));
            }

            if (entry.Overdue)
            {
                marks.Add(strings.Get("Dial.Overdue"));
            }

            var name = string.Join(", ", new[] { entry.Task.Title, span.Length == 0 ? strings.Get("Dial.NoTime") : span, length }.Concat(marks));
            return new DialTaskViewModel(
                entry.Id, entry.Task.Title, entry.Start, entry.Length, lane.Lane, lane.Of, colour, entry.IsDone, entry.Task.TopPriority, entry.Overdue, span, length, name)
            {
                Detail = string.Join(" · ", new[] { length }.Concat(marks)),
                DoneName = strings.Get("Dial.Complete", entry.Task.Title),
                PlaceName = strings.Get("Dial.PlaceNext", entry.Task.Title),
            };
        }

        Blocks = [.. face.Blocks.Select(Shown)];
        Tray = [.. face.Tray.Select(Shown)];
        Booked = DialRules.Booked(face.Blocks.Where(entry => !entry.IsDone).Select(entry => entry.ToBlock()));
        Habits = IsTomorrow ? habitsPage.DayRows(day, ShowHabitUndo) : habitsPage.TodayRows(ShowHabitUndo);
        DayTitle = strings.Get(IsTomorrow ? "Dial.TitleTomorrow" : "Dial.TitleToday", day.ToString("ddd d MMM", CultureInfo.CurrentCulture));
        EventsText = string.Join(" · ", EventRules.Ongoing(events.All(), day).Select(one => EventText.Ongoing(one, strings)));
        if (SelectedId is { } id && Tray.All(item => item.Id != id))
        {
            SelectedId = null;
        }

        Measure(face);
        FaceChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A clock time and its end, "09:00 to 10:30".</summary>
    public string Range(int start, int length) => strings.Get("Length.Range", Clock(start), Clock(start + length));

    public string Clock(int minute) => DialRules.Clock(minute).ToString("t", CultureInfo.CurrentCulture);

    public DialTaskViewModel? Find(string id) => Blocks.Concat(Tray).FirstOrDefault(item => item.Id == id);

    /// <summary>Where the neighbours would step while a block is over this time.</summary>
    public IReadOnlyDictionary<string, int> RoomFor(string id, int start, int length) => actions.RoomFor(id, Day, start, length);

    public void Place(string id, int minute)
    {
        var item = Find(id);
        if (item is null)
        {
            return;
        }

        var start = DialRules.Fit(minute, item.Length, StartHour);
        Apply(actions.Place(id, Day, start), strings.Get(item.Start is null ? "Dial.Scheduled" : "Dial.Moved", item.Title, Range(start, item.Length)));
        SelectedId = null;
    }

    public void Resize(string id, int start, int length)
    {
        if (Find(id) is { } item)
        {
            Apply(actions.Resize(id, Day, start, length), strings.Get("Dial.Resized", item.Title, Range(start, length)));
        }
    }

    /// <summary>Moves a block's whole time (edge 0), its start (-1) or its end (1) by one step.</summary>
    public void Nudge(string id, int edge, int direction)
    {
        if (Find(id) is not { Start: { } start } item)
        {
            return;
        }

        var step = Step;
        int Next(int minute) => (direction > 0 ? (int)Math.Floor(minute / (double)step) + 1 : (int)Math.Ceiling(minute / (double)step) - 1) * step;
        var dayStart = DialRules.DayStart(StartHour);
        var end = start + item.Length;
        if (edge == 0)
        {
            Place(id, Next(start));
        }
        else if (edge > 0)
        {
            Resize(id, start, Math.Clamp(Next(end), start + DialRules.MinLength, dayStart + DialRules.Day) - start);
        }
        else
        {
            var from = Math.Clamp(Next(start), dayStart, end - DialRules.MinLength);
            Resize(id, from, end - from);
        }
    }

    /// <summary>Puts an untimed task into the first free gap from now, or from waking on tomorrow.</summary>
    public void PlaceNext(string id)
    {
        if (Find(id) is not { } item)
        {
            return;
        }

        var from = IsToday ? Math.Max(ViewMinute, Wake) : Wake;
        var taken = Blocks.Where(block => block.Id != id && block.Start is not null)
            .Select(block => new DialBlock(block.Id, block.Start!.Value, block.Start.Value + block.Length))
            .ToList();
        var end = DialRules.DayStart(StartHour) + DialRules.Day;
        var slot = DialRules.FreeSlot(taken, from, item.Length, Math.Max(Bed, from), Step)
            ?? DialRules.FreeSlot(taken, from, item.Length, end, Step)
            ?? (int)Math.Ceiling(from / (double)Step) * Step;
        Place(id, slot);
    }

    public void Untime(string id)
    {
        if (Find(id) is { } item)
        {
            Apply(actions.Untime(id, Day), strings.Get("Dial.Untimed", item.Title));
        }
    }

    /// <summary>Sends a task to the other day, keeping its time.</summary>
    public void SendAway(string id)
    {
        if (Find(id) is { } item)
        {
            var other = IsTomorrow ? Today() : Today().AddDays(1);
            Apply(actions.SendTo(id, other), strings.Get(IsTomorrow ? "Dial.SentToday" : "Dial.SentTomorrow", item.Title));
        }
    }

    public void ToggleDone(string id)
    {
        if (Find(id) is not { } item)
        {
            return;
        }

        Apply(actions.ToggleDone(id), strings.Get(item.IsDone ? "Dial.Reopened" : "Lists.Done", item.Title));
        if (!item.IsDone)
        {
            if (settings.Appearance.CompletionSound)
            {
                tick.Play();
            }

            Celebrate?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Drop(string id)
    {
        if (Find(id) is { } item)
        {
            Apply(actions.Drop(id), strings.Get("Dial.Dropped", item.Title));
        }
    }

    public void ToggleTop(string id)
    {
        if (Find(id) is not { } item)
        {
            return;
        }

        var done = actions.ToggleTop(id);
        if (done is null)
        {
            Show(strings.Get("Dial.TopFull", PlanRules.MaxPriorities));
            return;
        }

        Apply(done, strings.Get(item.IsTop ? "Dial.TopOff" : "Dial.TopOn", item.Title));
    }

    public void Open(string id) => openTask(id);

    /// <summary>Previews another time: the light, the past shading and the over line follow; nothing is saved.</summary>
    public void Scrub(int minute)
    {
        if (IsTomorrow)
        {
            return;
        }

        var start = DialRules.DayStart(StartHour);
        preview = Math.Clamp(minute, start, start + DialRules.Day - 1);
        IsPreviewing = true;
        Measure(DialFace.Of(tasks.All(), Day, Today(), StartHour));
        FaceChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    public void BackToNow()
    {
        preview = null;
        IsPreviewing = false;
        Refresh();
    }

    [RelayCommand]
    private void PlanTomorrow() => openPlan();

    [RelayCommand]
    private void CompleteTask(DialTaskViewModel item) => ToggleDone(item.Id);

    [RelayCommand]
    private void ScheduleTask(DialTaskViewModel item) => PlaceNext(item.Id);

    [RelayCommand]
    public void Undo()
    {
        if (undos.Count == 0)
        {
            return;
        }

        var (_, undo) = undos[^1];
        undos.RemoveAt(undos.Count - 1);
        HideUndo();
        undo();
        Refresh();
    }

    partial void OnIsTomorrowChanged(bool value)
    {
        preview = null;
        IsPreviewing = false;
        SelectedId = null;
        Refresh();
    }

    partial void OnSelectedIdChanged(string? value) => FaceChanged?.Invoke(this, EventArgs.Empty);

    private void Tick()
    {
        if (preview is null)
        {
            Refresh();
        }
    }

    private void Measure(DialFace face)
    {
        var capacity = DialRules.Capacity(face.Load(), IsTomorrow ? Wake : ViewMinute, Wake, Bed);
        IsOver = capacity.Over > 0;
        LoadText = capacity.Over switch
        {
            > 0 => strings.Get("Dial.Over", ViewModels.LengthText.Of(capacity.Over, strings)),
            < 0 => strings.Get("Dial.Free", ViewModels.LengthText.Of(-capacity.Over, strings)),
            _ => strings.Get("Dial.Full"),
        };
        var notes = new List<string>();
        if (capacity.Waiting > 0)
        {
            notes.Add(strings.Get("Dial.Waiting", capacity.Waiting));
        }

        if (capacity.BookedTwice > 0)
        {
            notes.Add(strings.Get("Dial.BookedTwice", ViewModels.LengthText.Of(capacity.BookedTwice, strings)));
        }

        NotesText = string.Join(" · ", notes);
    }

    private void Apply(DialUndo? done, string text)
    {
        if (done is null)
        {
            return;
        }

        if (done.MadeRoom > 0)
        {
            text = strings.Get("Dial.MadeRoom", text, done.MadeRoom);
        }

        Push(text, done.Undo);
        Refresh();
    }

    private void ShowHabitUndo(string text, Action undo) => Push(text, undo);

    private void Push(string text, Action undo)
    {
        undos.Add((text, undo));
        if (undos.Count > UndoDepth)
        {
            undos.RemoveAt(0);
        }

        Show(text);
    }

    private void Show(string text)
    {
        undoShown?.Dispose();
        UndoText = text;
        HasUndo = true;
        undoShown = time.CreateTimer(_ => runOnUi(HideUndo), null, UndoShownFor, Timeout.InfiniteTimeSpan);
    }

    private void HideUndo()
    {
        undoShown?.Dispose();
        undoShown = null;
        HasUndo = false;
    }

    private DateOnly Today() => PlanningDay.Of(time.GetLocalNow().DateTime, settings.DayStartHour);
}
