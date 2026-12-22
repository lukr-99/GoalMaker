namespace GoalMaker.Core.Planning;

/// <summary>What still has to fit against the time left (docs/day-dial.md, "Over and free").</summary>
public sealed record DialCapacity(int Load, int Room, int Waiting, int BookedTwice)
{
    /// <summary>Above zero: that much too much. Below: that much free.</summary>
    public int Over => Load - Room;
}
