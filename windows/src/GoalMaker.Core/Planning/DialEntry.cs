namespace GoalMaker.Core.Planning;

/// <summary>
/// A task on a face of the dial (docs/day-dial.md): a block when it has a <see cref="Start"/> (in day
/// minutes), else in the tray. <see cref="Length"/> is what it is drawn and counted as.
/// </summary>
public sealed record DialEntry(TaskItem Task, int? Start, int Length, bool Overdue = false)
{
    public string Id => Task.Id;

    public bool IsDone => Task.State == TaskState.Done;

    public int End => (Start ?? 0) + Length;

    public DialBlock ToBlock() => new(Id, Start ?? 0, End, IsDone);
}
