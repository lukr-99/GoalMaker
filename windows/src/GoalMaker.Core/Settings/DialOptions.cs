namespace GoalMaker.Core.Settings;

/// <summary>The Day Dial's settings on one device (docs/day-dial.md): the hours awake, the snap step and whether neighbours step aside.</summary>
public sealed record DialOptions(TimeOnly Wake, TimeOnly Bed, int Snap, bool MakeRoom)
{
    public static DialOptions Default { get; } = new(new TimeOnly(7, 0), new TimeOnly(23, 0), 15, true);
}
