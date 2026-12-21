namespace GoalMaker.Core.Planning;

/// <summary>
/// How a press on a block ended: whether the pointer moved, how long it was held, which end was dragged,
/// and where it let go, in ring units from the middle, with the outward speed in units per millisecond.
/// </summary>
public sealed record DialRelease(
    bool Moved,
    bool Completable = false,
    double HeldMs = 0,
    bool Edge = false,
    double Radius = DialRules.RingRadius,
    double GrabRadius = DialRules.RingRadius,
    double Speed = 0,
    DialDrop Over = DialDrop.None);
