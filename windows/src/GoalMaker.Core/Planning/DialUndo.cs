namespace GoalMaker.Core.Planning;

/// <summary>A change made from the dial: how many other blocks stepped aside, and the way back.</summary>
public sealed record DialUndo(Action Undo, int MadeRoom = 0);
