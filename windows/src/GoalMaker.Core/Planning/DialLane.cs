namespace GoalMaker.Core.Planning;

/// <summary>Which lane of the band a block takes, and how many lanes its cluster has.</summary>
public sealed record DialLane(int Lane, int Of);
