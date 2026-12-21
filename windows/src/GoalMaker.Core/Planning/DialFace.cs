namespace GoalMaker.Core.Planning;

/// <summary>The tasks on one face: the blocks on the ring in time order, and the tray beside it.</summary>
public sealed record DialFace(DateOnly Day, IReadOnlyList<DialEntry> Blocks, IReadOnlyList<DialEntry> Tray)
{
    /// <summary>
    /// The face of <paramref name="day"/>: the tasks planned that day, timed ones on the ring, open untimed
    /// ones in the tray; today's tray also holds what is overdue.
    /// </summary>
    public static DialFace Of(IEnumerable<TaskItem> tasks, DateOnly day, DateOnly today, int startHour)
    {
        var live = tasks.Where(task => !task.Deleted && task.State != TaskState.Dropped).ToList();
        var planned = live.Where(task => task.PlannedDate == day).ToList();
        var blocks = planned
            .Where(task => task.PlannedTime is not null)
            .Select(task => new DialEntry(task, DialRules.DayMinute(task.PlannedTime!.Value, startHour), task.DurationMinutes ?? DialRules.DefaultLength))
            .OrderBy(entry => entry.Start)
            .ThenByDescending(entry => entry.Length)
            .ThenBy(entry => entry.Id, StringComparer.Ordinal);
        var overdue = day == today
            ? live.Where(task => task.State == TaskState.Open && task.PlannedDate < today).OrderBy(task => task.PlannedDate)
            : Enumerable.Empty<TaskItem>();
        var tray = planned
            .Where(task => task.State == TaskState.Open && task.PlannedTime is null)
            .OrderByDescending(task => task.TopPriority)
            .ThenBy(task => task.CreatedAt, StringComparer.Ordinal)
            .ThenBy(task => task.Id, StringComparer.Ordinal)
            .Select(task => new DialEntry(task, null, task.DurationMinutes ?? DialRules.DefaultLength))
            .Concat(overdue.Select(task => new DialEntry(task, null, task.DurationMinutes ?? DialRules.DefaultLength, Overdue: true)));
        return new DialFace(day, [.. blocks], [.. tray]);
    }

    /// <summary>The over and free line's input: today's overdue tasks are left out.</summary>
    public IReadOnlyList<DialLoad> Load() =>
    [
        .. Blocks.Concat(Tray.Where(entry => !entry.Overdue))
            .Select(entry => new DialLoad(entry.Start, entry.Task.DurationMinutes, entry.IsDone)),
    ];
}
