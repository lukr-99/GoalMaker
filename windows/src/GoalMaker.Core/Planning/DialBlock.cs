namespace GoalMaker.Core.Planning;

/// <summary>A stretch of day minutes on the ring. A fixed one (done) never steps aside.</summary>
public sealed record DialBlock(string Id, int Start, int End, bool Fixed = false)
{
    public int Length => End - Start;
}
