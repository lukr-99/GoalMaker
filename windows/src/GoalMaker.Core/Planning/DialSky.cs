namespace GoalMaker.Core.Planning;

/// <summary>The sky at a clock minute: the wash's colour, its wished strength and whether it is daylight.</summary>
public sealed record DialSky(int Red, int Green, int Blue, double Alpha, bool Daylight);
