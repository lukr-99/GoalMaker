namespace GoalMaker.Core.Planning;

/// <summary>A task as the over and free line counts it: its start in day minutes (null: untimed), its length and whether it is done.</summary>
public sealed record DialLoad(int? Start, int? Length, bool Done = false);
