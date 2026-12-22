namespace GoalMaker.Core.Planning;

/// <summary>What a drag or a hold ends in (docs/day-dial.md, "Gestures").</summary>
public enum DialOutcome
{
    None,
    Complete,
    Move,
    Resize,
    Tomorrow,
    Untime,
}
