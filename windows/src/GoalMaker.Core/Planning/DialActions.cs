namespace GoalMaker.Core.Planning;

/// <summary>
/// Everything the dial does to a task (docs/day-dial.md): the pointer, the keyboard and the buttons all
/// come here. Each change returns its own undo, which puts every task it touched back exactly; null when
/// nothing changed.
/// </summary>
public sealed class DialActions(TaskList tasks, Func<DateOnly> today, Func<int> startHour, Func<int> wake, Func<bool> makeRoom)
{
    /// <summary>Puts a task on <paramref name="day"/>'s ring at <paramref name="minute"/>, keeping its length.</summary>
    public DialUndo? Place(string id, DateOnly day, int minute) =>
        tasks.Find(id) is { } task ? Set(task, day, minute, task.DurationMinutes) : null;

    /// <summary>A new start and length, from dragging an end or the keys.</summary>
    public DialUndo? Resize(string id, DateOnly day, int start, int length) =>
        tasks.Find(id) is { } task ? Set(task, day, start, Math.Clamp(length, DialRules.MinLength, DialRules.Day)) : null;

    /// <summary>Keeps the task on <paramref name="day"/> and takes its time away.</summary>
    public DialUndo? Untime(string id, DateOnly day) =>
        tasks.Find(id) is { } task && (task.PlannedDate != day || task.PlannedTime is not null)
            ? Undoable([id], () => tasks.Schedule(id, day, null))
            : null;

    /// <summary>Moves the task to the other day, keeping its time.</summary>
    public DialUndo? SendTo(string id, DateOnly day) =>
        tasks.Find(id) is { } task && task.PlannedDate != day
            ? Undoable([id], () => tasks.Schedule(id, day, task.PlannedTime))
            : null;

    /// <summary>Ticks an open task, or reopens a done one.</summary>
    public DialUndo? ToggleDone(string id)
    {
        if (tasks.Find(id) is not { } task)
        {
            return null;
        }

        return Undoable([id], () => tasks.SetDone(id, task.State == TaskState.Open));
    }

    public DialUndo? Drop(string id) =>
        tasks.Find(id) is { State: not TaskState.Dropped } ? Undoable([id], () => tasks.Drop(id)) : null;

    /// <summary>Makes or unmakes a top priority; null when the day already has its three.</summary>
    public DialUndo? ToggleTop(string id)
    {
        if (tasks.Find(id) is not { } task)
        {
            return null;
        }

        if (!task.TopPriority && tasks.All().Count(other => other.TopPriority && other.State != TaskState.Dropped && other.PlannedDate == task.PlannedDate) >= PlanRules.MaxPriorities)
        {
            return null;
        }

        return Undoable([id], () => tasks.SetTopPriority(id, !task.TopPriority));
    }

    /// <summary>Where the blocks around <paramref name="id"/> would go if it took this time; empty when making room is off.</summary>
    public IReadOnlyDictionary<string, int> RoomFor(string id, DateOnly day, int start, int length)
    {
        if (!makeRoom())
        {
            return new Dictionary<string, int>();
        }

        var hour = startHour();
        var blocks = DialFace.Of(tasks.All(), day, today(), hour).Blocks
            .Where(entry => entry.Id != id)
            .Select(entry => entry.ToBlock())
            .Append(new DialBlock(id, start, start + length))
            .ToList();
        // Neighbours never step to before the wake time; one with no room after it stays where it was.
        return DialRules.MakeRoom(blocks, id, wake(), DialRules.DayStart(hour) + DialRules.Day);
    }

    private DialUndo? Set(TaskItem task, DateOnly day, int minute, int? length)
    {
        var hour = startHour();
        var drawn = length ?? DialRules.DefaultLength;
        var start = DialRules.Fit(minute, drawn, hour);
        var time = DialRules.Clock(start);
        if (task.PlannedDate == day && task.PlannedTime == time && task.DurationMinutes == length)
        {
            return null;
        }

        var room = RoomFor(task.Id, day, start, drawn);
        var undo = Undoable([task.Id, .. room.Keys], () =>
        {
            tasks.Schedule(task.Id, day, time);
            if (task.DurationMinutes != length)
            {
                tasks.SetLength(task.Id, length);
            }

            foreach (var (other, at) in room)
            {
                tasks.Schedule(other, day, DialRules.Clock(at));
            }
        });
        return undo with { MadeRoom = room.Count };
    }

    private DialUndo Undoable(IEnumerable<string> ids, Action change)
    {
        var before = tasks.Snapshot(ids);
        change();
        return new DialUndo(() => tasks.Restore(before));
    }
}
