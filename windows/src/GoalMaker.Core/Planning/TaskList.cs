using System.Globalization;
using System.Text.Json.Nodes;
using GoalMaker.Core.Composer;
using GoalMaker.Core.Sync;

namespace GoalMaker.Core.Planning;

/// <summary>
/// Tasks as the lists need them: read from the replica, written through its outbox. Every write
/// asks for a sync. Finishing a repeating task makes its next occurrence (docs/repeating.md);
/// <paramref name="today"/> is the planning day that counts from.
/// </summary>
public sealed class TaskList
{
    private const string Table = "tasks";
    private const string TagLinks = "task_tags";
    private const string SeriesId = "series_id";
    private const string GoalId = "goal_id";
    private const string Goals = "goals";
    private const string BoardArchivedAt = "board_archived_at";

    // The server gives an item its number (docs/projects.md, "Item ids"); this app only reads it.
    private const string ItemNumber = "item_number";
    private const string FocusPosition = "focus_position";
    private const string Duration = "duration_minutes";
    private static readonly TimeOnly Noon = new(12, 0);
    private const int MaxTitle = 500;
    private const int MaxNotes = 20_000;
    private readonly IReplica replica;
    private readonly NewRows rows;
    private readonly AreaList areas;
    private readonly TagList tags;
    private readonly ProjectList projects;
    private readonly Action requestSync;
    private readonly Func<DateOnly> today;

    // Every page that shows tasks reads them all after a change, so the first read is kept until the
    // next change (GM-121). The version stops a read that raced a change from keeping old rows: a change
    // bumps it, and a read is kept only if it is still the version the read began at. Both happen under
    // the gate, so a change can't fall between that check and the keeping.
    private readonly Lock everyGate = new();
    private IReadOnlyList<TaskItem>? every;
    private long version;

    public TaskList(IReplica replica, NewRows rows, AreaList areas, TagList tags, ProjectList projects, Action requestSync, Func<DateOnly> today)
    {
        this.today = today;
        this.replica = replica;
        this.rows = rows;
        this.areas = areas;
        this.tags = tags;
        this.projects = projects;
        this.requestSync = requestSync;
        replica.Changed += (_, changed) =>
        {
            if (changed == Table)
            {
                // The copy of every task is stale now; the next All() reads them again.
                lock (everyGate)
                {
                    version++;
                    every = null;
                }

                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public event EventHandler? Changed;

    /// <summary>Open, not deleted, oldest first.</summary>
    public IReadOnlyList<TaskItem> Open() =>
        [.. replica.All(Table)
            .Where(row => row[SyncedTable.DeletedAt] is null && (string?)row["status"] == "open")
            .Select(ToItem)
            .OrderBy(item => item.CreatedAt, StringComparer.Ordinal)];

    /// <summary>Every task that isn't deleted, whatever its status: what the list rules work from.</summary>
    public IReadOnlyList<TaskItem> All()
    {
        long before;
        lock (everyGate)
        {
            if (every is { } kept)
            {
                return kept;
            }

            before = version;
        }

        // Read outside the gate, so a change waits for nothing but the bookkeeping.
        TaskItem[] read = [.. replica.All(Table).Where(row => row[SyncedTable.DeletedAt] is null).Select(ToItem)];
        lock (everyGate)
        {
            if (version == before)
            {
                every = read;
            }
        }

        return read;
    }

    /// <summary>Brings a deleted task back (undo).</summary>
    public void Restore(string id) => Change(id, row => row[SyncedTable.DeletedAt] = null);

    public TaskItem? Add(string title) => Add(new ComposerDraft(title, null, null, [], null, null, false, false, null, null, []));

    /// <summary>
    /// Saves what a composer line says (docs/composer.md): the task, a new area, project or tags it
    /// names, and the tag links, in one transaction. A <c>?</c> item is an idea, which lands in the
    /// backlog when it has a project. Null when the title is blank or nobody is signed in.
    /// </summary>
    public TaskItem? Add(ComposerDraft draft, string notes = "")
    {
        var title = draft.Title.Trim();
        if (title.Length == 0 || rows.Owner() is null)
        {
            return null;
        }

        TaskItem? item = null;
        replica.InTransaction(() =>
        {
            var areaId = draft.Area is { } area ? areas.FindOrCreate(area)?.Id : null;
            var projectId = draft.Project is { } named ? projects.FindOrCreate(named)?.Id : null;
            var itemType = draft.Idea ? ProjectRules.Idea : ProjectRules.Task;
            var tagIds = draft.Tags.Select(tags.FindOrCreate).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
            var task = rows.Create(Table, new Dictionary<string, JsonNode?>
            {
                ["title"] = title.Length > MaxTitle ? title[..MaxTitle] : title,
                ["notes"] = notes.Length > MaxNotes ? notes[..MaxNotes] : notes,
                ["top_priority"] = draft.TopPriority,
                ["status"] = "open",
                ["position"] = 0.0,
                ["moved_count"] = 0,
                ["planned_date"] = draft.PlannedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["planned_time"] = draft.PlannedTime?.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                ["area_id"] = areaId,
                ["recurrence"] = draft.Repeat,
                ["project_id"] = projectId,
                ["item_type"] = itemType,
                // Every column the server has must carry a value: a null defeats its default.
                ["priority"] = ProjectRules.Normal,
                ["board_column"] = projectId is null ? null : ProjectRules.ColumnFor(itemType),
                // Anything typed into an app is the owner's (docs/projects.md).
                ["made_by"] = ProjectRules.Owner,
                [Duration] = draft.Length,
            });
            if (task is null)
            {
                return;
            }

            if (draft.Repeat is not null)
            {
                task[SeriesId] = (string?)task[SyncedTable.Id];
            }

            replica.Queue(Table, task);
            foreach (var tagId in tagIds)
            {
                if (rows.Create(TagLinks, new Dictionary<string, JsonNode?> { ["task_id"] = (string?)task[SyncedTable.Id], ["tag_id"] = tagId }) is { } link)
                {
                    replica.Queue(TagLinks, link);
                }
            }

            item = ToItem(task);
        });
        if (item is not null)
        {
            requestSync();
        }

        return item;
    }

    public void SetDone(string id, bool done)
    {
        if (done)
        {
            Finish(id, "done");
        }
        else
        {
            Reopen(id, _ => { });
        }
    }

    /// <summary>
    /// Finishes the task as done on planning <paramref name="day"/>, from the calendar (docs/calendar.md):
    /// a day gone by stamps its noon in <paramref name="zone"/>, so the stats and the archive count it on
    /// that day; today or a day still to come stamps now.
    /// </summary>
    public void FinishOn(string id, DateOnly day, DateOnly today, TimeZoneInfo zone) =>
        Finish(id, "done", day < today ? new DateTimeOffset(day.ToDateTime(Noon), zone.GetUtcOffset(day.ToDateTime(Noon))) : null);

    public void Delete(string id) => Change(id, row => row[SyncedTable.DeletedAt] = rows.Timestamp());

    /// <summary>Plans the task for <paramref name="day"/>, keeping its time; reopens it if it was done or dropped (Plan tomorrow).</summary>
    public void Plan(string id, DateOnly day) => Reopen(id, row =>
    {
        var current = ToItem(row);
        row["moved_count"] = PlanRules.Moves(current.PlannedDate, day, current.MovedCount);
        row["planned_date"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    });

    /// <summary>Drops the task: it stays in the history but leaves every list. A repeating task moves on.</summary>
    public void Drop(string id) => Finish(id, "dropped");

    /// <summary>
    /// After a sync that pulled rows: drops all but one open occurrence of each series, the same way
    /// on every device (docs/repeating.md). True when it changed something.
    /// </summary>
    public bool RepairSeries()
    {
        var drop = Occurrences.ToDrop(All());
        if (drop.Count == 0)
        {
            return false;
        }

        replica.InTransaction(() =>
        {
            foreach (var id in drop)
            {
                if (replica.Get(Table, id) is { } row)
                {
                    row["status"] = "dropped";
                    row["completed_at"] = null;
                    replica.Queue(Table, row);
                }
            }
        });
        requestSync();
        return true;
    }

    public void SetTopPriority(string id, bool top) => Change(id, row => row["top_priority"] = top);

    /// <summary>The task with this id, whatever its status, or null when it is gone.</summary>
    public TaskItem? Find(string id) => All().FirstOrDefault(task => task.Id == id);

    /// <summary>A new title. False when it is blank, which the task can't have.</summary>
    public bool Rename(string id, string title)
    {
        var trimmed = title.Trim();
        trimmed = trimmed.Length > MaxTitle ? trimmed[..MaxTitle] : trimmed;
        if (trimmed.Length == 0)
        {
            return false;
        }

        Change(id, row => row["title"] = trimmed);
        return true;
    }

    /// <summary>The notes, in light Markdown (docs/archive.md), up to 20,000 characters.</summary>
    public void SetNotes(string id, string notes) => Change(id, row => row["notes"] = notes.Length > MaxNotes ? notes[..MaxNotes] : notes);

    /// <summary>
    /// The planned day and time, without reopening the task (Plan tomorrow's <see cref="Plan"/> does
    /// that). A time needs a day, so no day clears the time too.
    /// </summary>
    public void Schedule(string id, DateOnly? day, TimeOnly? time) => Change(id, row =>
    {
        var current = ToItem(row);
        row["moved_count"] = PlanRules.Moves(current.PlannedDate, day, current.MovedCount);
        row["planned_date"] = day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        row["planned_time"] = day is null ? null : time?.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    });

    /// <summary>How long the task takes (docs/day-dial.md), 5 to 1440 minutes, or null for no length.</summary>
    public void SetLength(string id, int? minutes) => Change(id, row => row[Duration] = minutes is { } value ? Math.Clamp(value, DialRules.MinLength, DialRules.Day) : null);

    /// <summary>The tasks as they are now, for <see cref="Restore(TaskSnapshot)"/> to put back exactly (the Day Dial's undo).</summary>
    public TaskSnapshot Snapshot(IEnumerable<string> ids) =>
        new([.. ids.Distinct(StringComparer.Ordinal).Select(id => replica.Get(Table, id)).OfType<JsonObject>().Select(row => (JsonObject)row.DeepClone())]);

    /// <summary>
    /// Puts back the plan, length, status and priority the snapshot holds. A task that was open and has
    /// since been finished takes back the next occurrence that finishing made, if that is still open.
    /// </summary>
    public void Restore(TaskSnapshot snapshot)
    {
        var changed = false;
        replica.InTransaction(() =>
        {
            foreach (var before in snapshot.Rows)
            {
                var id = (string)before[SyncedTable.Id]!;
                if (replica.Get(Table, id) is not { } row)
                {
                    continue;
                }

                var reopens = (string?)row["status"] != "open" && (string?)before["status"] == "open";
                foreach (var column in TaskSnapshot.Columns)
                {
                    row[column] = before[column]?.DeepClone();
                }

                replica.Queue(Table, row);
                if (reopens && replica.Get(Table, Occurrences.SuccessorId(id)) is { } next
                    && next[SyncedTable.DeletedAt] is null && (string?)next["status"] == "open")
                {
                    next[SyncedTable.DeletedAt] = rows.Timestamp();
                    replica.Queue(Table, next);
                }

                changed = true;
            }
        });
        if (changed)
        {
            requestSync();
        }
    }

    public void SetDeadline(string id, DateOnly? day) => Change(id, row => row["deadline"] = day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    public void SetArea(string id, string? areaId) => Change(id, row => row["area_id"] = areaId);

    /// <summary>Makes the task serve <paramref name="goalId"/> (docs/goals.md), or no goal when it is null.</summary>
    public void SetGoal(string id, string? goalId) => Change(id, row => row[GoalId] = goalId);

    /// <summary>
    /// How the task repeats (docs/repeating.md), or not at all when <paramref name="rule"/> is null.
    /// False for a rule the apps can't follow. A task that starts repeating becomes the first of its series.
    /// </summary>
    public bool SetRecurrence(string id, string? rule)
    {
        if (rule is not null && Planning.Recurrence.Parse(rule) is null)
        {
            return false;
        }

        Change(id, row =>
        {
            row["recurrence"] = rule;
            if (rule is not null && row[SeriesId] is null)
            {
                row[SeriesId] = id;
            }
        });
        return true;
    }

    /// <summary>Links the task to exactly these tags, by name, creating tags it names for the first time.</summary>
    public void SetTags(string id, IEnumerable<string> names)
    {
        replica.InTransaction(() =>
        {
            var wanted = names.Select(tags.FindOrCreate).OfType<string>().ToHashSet(StringComparer.Ordinal);
            var links = replica.All(TagLinks).Where(link => (string?)link["task_id"] == id && link[SyncedTable.DeletedAt] is null).ToList();
            foreach (var link in links.Where(link => !wanted.Contains((string?)link["tag_id"] ?? string.Empty)))
            {
                link[SyncedTable.DeletedAt] = rows.Timestamp();
                replica.Queue(TagLinks, link);
            }

            var linked = links.Select(link => (string?)link["tag_id"]).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var tagId in wanted.Where(tagId => !linked.Contains(tagId)))
            {
                if (rows.Create(TagLinks, new Dictionary<string, JsonNode?> { ["task_id"] = id, ["tag_id"] = tagId }) is { } link)
                {
                    replica.Queue(TagLinks, link);
                }
            }
        });
        requestSync();
    }

    // Done or dropped; an open repeating task makes its next occurrence in the same transaction.
    /// <summary>
    /// Puts a task in a project, or takes it out of one (docs/projects.md). A new item lands in the
    /// column its type calls for; taking it out leaves a plain task with no column and no milestone. An
    /// item that changes project shows no id until the server has given it its new number.
    /// </summary>
    public void SetProject(string id, string? projectId, string itemType = ProjectRules.Task) => Change(id, row =>
    {
        if ((string?)row["project_id"] != projectId)
        {
            row[ItemNumber] = null;
        }

        row["project_id"] = projectId;
        if (projectId is null)
        {
            row["board_column"] = null;
            row["milestone_id"] = null;
            KeepOnBoard(row);
            return;
        }

        row["item_type"] = itemType;
        row["board_column"] = (string?)row["board_column"] ?? ProjectRules.ColumnFor(itemType);
    });

    /// <summary>
    /// Moves an item to a board column: dropped drops the task and keeps the column it is stored in,
    /// done finishes it, and any other column reopens a done or dropped one.
    /// </summary>
    public void SetBoardColumn(string id, string column)
    {
        if (!ProjectRules.BoardColumns.Contains(column) || Find(id) is not { ProjectId: not null } item)
        {
            return;
        }

        switch (ProjectRules.Moved(column, item.State))
        {
            case TaskState.Dropped:
                if (item.State != TaskState.Dropped)
                {
                    Drop(id);
                }

                return;
            case TaskState.Done when item.State != TaskState.Done:
                SetDone(id, true);
                break;
            case TaskState.Open when item.State != TaskState.Open:
                SetDone(id, false);
                break;
        }

        Change(id, row => row["board_column"] = column);
    }

    /// <summary>
    /// Takes a done project item off its board by hand, or puts it back (docs/projects.md). It stays done,
    /// in the archive and in search. False for an item that isn't done or has no project.
    /// </summary>
    public bool SetBoardArchived(string id, bool archived)
    {
        if (Find(id) is not { ProjectId: not null, State: TaskState.Done })
        {
            return false;
        }

        Change(id, row => row[BoardArchivedAt] = archived ? rows.Timestamp() : null);
        return true;
    }

    /// <summary>What kind of item this is: a task, an idea or a bug.</summary>
    public void SetItemType(string id, string itemType)
    {
        if (itemType is ProjectRules.Task or ProjectRules.Idea or ProjectRules.Bug)
        {
            Change(id, row => row["item_type"] = itemType);
        }
    }

    /// <summary>How important the task is: low, normal, high or urgent.</summary>
    public void SetPriority(string id, string priority)
    {
        if (ProjectRules.Priorities.Contains(priority))
        {
            Change(id, row => row["priority"] = priority);
        }
    }

    /// <summary>The milestone of the item's own project, or none.</summary>
    public void SetMilestone(string id, string? milestoneId) => Change(id, row => row["milestone_id"] = milestoneId);

    private static TaskState StateOf(string status) => status switch
    {
        "done" => TaskState.Done,
        "dropped" => TaskState.Dropped,
        _ => TaskState.Open,
    };

    // Done or dropped; at is when it was done, now unless the calendar says a day gone by.
    private void Finish(string id, string status, DateTimeOffset? at = null)
    {
        var changed = false;
        replica.InTransaction(() =>
        {
            if (replica.Get(Table, id) is not { } row)
            {
                return;
            }

            var wasOpen = (string?)row["status"] == "open";
            row["status"] = status;
            row["completed_at"] = status == "done" ? (at is { } stamp ? SyncRules.Format(stamp) : rows.Timestamp()) : null;
            if ((string?)row["board_column"] is { } column)
            {
                row["board_column"] = ProjectRules.FinishedIn(StateOf(status), column);
            }

            KeepOnBoard(row);
            replica.Queue(Table, row);
            if (wasOpen)
            {
                MoveOn(row);
            }

            changed = true;
        });
        if (changed)
        {
            requestSync();
        }
    }

    // Open again; a finished occurrence takes back its next one if that is still open (docs/repeating.md).
    private void Reopen(string id, Action<JsonObject> edit)
    {
        var changed = false;
        replica.InTransaction(() =>
        {
            if (replica.Get(Table, id) is not { } row)
            {
                return;
            }

            var wasFinished = (string?)row["status"] != "open";
            row["status"] = "open";
            row["completed_at"] = null;
            if ((string?)row["board_column"] is { } column)
            {
                row["board_column"] = ProjectRules.FinishedIn(TaskState.Open, column);
            }

            edit(row);
            KeepOnBoard(row);
            replica.Queue(Table, row);
            if (wasFinished && replica.Get(Table, Occurrences.SuccessorId(id)) is { } next
                && next[SyncedTable.DeletedAt] is null && (string?)next["status"] == "open")
            {
                next[SyncedTable.DeletedAt] = rows.Timestamp();
                replica.Queue(Table, next);
            }

            changed = true;
        });
        if (changed)
        {
            requestSync();
        }
    }

    // The next occurrence copies this one's plan onto the rule's next day, with its tags; nothing when
    // the task doesn't repeat, the rule can't be followed, or the next occurrence is already there.
    private void MoveOn(JsonObject row)
    {
        var current = ToItem(row);
        if (Recurrence.Parse(current.Recurrence)?.Next(current.PlannedDate, today()) is not { } day)
        {
            return;
        }

        var nextId = Occurrences.SuccessorId(current.Id);
        if (replica.Get(Table, nextId) is { } existing && existing[SyncedTable.DeletedAt] is null)
        {
            return;
        }

        var next = rows.Create(Table, new Dictionary<string, JsonNode?>
        {
            [SyncedTable.Id] = nextId,
            ["title"] = row["title"]?.DeepClone(),
            ["notes"] = row["notes"]?.DeepClone() ?? string.Empty,
            ["top_priority"] = current.TopPriority,
            ["status"] = "open",
            ["position"] = 0.0,
            ["moved_count"] = 0,
            // The next occurrence is a plain task at this one's priority; every column the server
            // needs a value in gets one, or the push would be refused.
            ["item_type"] = ProjectRules.Task,
            ["priority"] = current.Priority,
            ["planned_date"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["planned_time"] = row["planned_time"]?.DeepClone(),
            ["area_id"] = current.AreaId,
            ["recurrence"] = current.Recurrence,
            [SeriesId] = Occurrences.SeriesOf(current),
            [GoalId] = GoalFor(current.GoalId, day),
            // Whoever made the series made its next occurrence too.
            ["made_by"] = current.MadeBy,
            [Duration] = current.DurationMinutes,
        });
        if (next is null)
        {
            return;
        }

        replica.Queue(Table, next);
        foreach (var link in replica.All(TagLinks))
        {
            if ((string?)link["task_id"] == current.Id && link[SyncedTable.DeletedAt] is null && (string?)link["tag_id"] is { } tagId
                && rows.Create(TagLinks, new Dictionary<string, JsonNode?>
                {
                    [SyncedTable.Id] = Occurrences.TagLinkId(nextId, tagId),
                    ["task_id"] = nextId,
                    ["tag_id"] = tagId,
                }) is { } copy)
            {
                replica.Queue(TagLinks, copy);
            }
        }
    }

    // The goal a next occurrence on day still serves: the current one's, while its period lasts (docs/repeating.md).
    private string? GoalFor(string? goalId, DateOnly day)
    {
        if (goalId is null || replica.Get(Goals, goalId) is not { } goal || goal[SyncedTable.DeletedAt] is not null
            || GoalRules.HorizonOf((string?)goal["horizon"]) is not { } horizon || (string?)goal["period_start"] is not { } text)
        {
            return null;
        }

        var start = DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return day >= start && day <= GoalRules.PeriodEnd(horizon, start) ? goalId : null;
    }

    // Only a done project item stays archived by hand: reopened, dropped or out of its project, it is
    // back, as the server's trigger does it (supabase/migrations/0018_board_archive.sql).
    private static void KeepOnBoard(JsonObject row)
    {
        if (row[BoardArchivedAt] is not null && ((string?)row["status"] != "done" || row["project_id"] is null))
        {
            row[BoardArchivedAt] = null;
        }
    }

    private void Change(string id, Action<JsonObject> edit)
    {
        var row = replica.Get(Table, id);
        if (row is null)
        {
            return;
        }

        edit(row);
        replica.Queue(Table, row);
        requestSync();
    }

    private static TaskItem ToItem(JsonObject row) => new(
        (string)row[SyncedTable.Id]!,
        (string?)row["title"] ?? string.Empty,
        (string?)row["status"] switch
        {
            "done" => TaskState.Done,
            "dropped" => TaskState.Dropped,
            _ => TaskState.Open,
        },
        (bool?)row["top_priority"] ?? false,
        (string?)row[SyncedTable.CreatedAt] ?? string.Empty,
        (string?)row["planned_date"] is { } date ? DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        (string?)row["planned_time"] is { } time ? TimeOnly.Parse(time, CultureInfo.InvariantCulture) : null,
        (string?)row["area_id"],
        (string?)row["recurrence"],
        SeriesId: (string?)row[SeriesId],
        Notes: (string?)row["notes"] ?? string.Empty,
        Deadline: (string?)row["deadline"] is { } deadline ? DateOnly.ParseExact(deadline, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        CompletedAt: (string?)row["completed_at"],
        GoalId: (string?)row[GoalId],
        MovedCount: row["moved_count"] is System.Text.Json.Nodes.JsonValue moved && moved.TryGetValue<long>(out var count) ? (int)count : 0,
        ProjectId: (string?)row["project_id"],
        ItemType: (string?)row["item_type"] ?? ProjectRules.Task,
        BoardColumn: (string?)row["board_column"],
        Priority: (string?)row["priority"] ?? ProjectRules.Normal,
        MilestoneId: (string?)row["milestone_id"],
        Position: row["position"] is System.Text.Json.Nodes.JsonValue place && place.TryGetValue<double>(out var at) ? at : 0,
        MadeBy: (string?)row["made_by"] ?? ProjectRules.Owner,
        BoardArchivedAt: (string?)row[BoardArchivedAt],
        ItemNumber: row[ItemNumber] switch
        {
            System.Text.Json.Nodes.JsonValue value when value.TryGetValue<long>(out var number) => (int)number,
            System.Text.Json.Nodes.JsonValue value when value.TryGetValue<int>(out var number) => number,
            _ => null,
        },
        FocusPosition: row[FocusPosition] is System.Text.Json.Nodes.JsonValue fp && fp.TryGetValue<double>(out var fpos) ? fpos : null,
        DurationMinutes: row[Duration] switch
        {
            System.Text.Json.Nodes.JsonValue value when value.TryGetValue<long>(out var minutes) => (int)minutes,
            System.Text.Json.Nodes.JsonValue value when value.TryGetValue<int>(out var minutes) => minutes,
            _ => null,
        });

    public void SetFocusPosition(string id, double? position) => Change(id, row =>
    {
        if (position is { } pos)
            row[FocusPosition] = System.Text.Json.Nodes.JsonValue.Create(pos);
        else
            row[FocusPosition] = null;
    });
}
