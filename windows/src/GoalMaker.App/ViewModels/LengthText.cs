using GoalMaker.App.Localization;

namespace GoalMaker.App.ViewModels;

/// <summary>A number of minutes in words: "45 min", "2 h", "1 h 30 min".</summary>
public static class LengthText
{
    public static string Of(int minutes, IStrings strings) => (minutes / 60, minutes % 60) switch
    {
        (0, var rest) => strings.Get("Length.Minutes", rest),
        (var hours, 0) => strings.Get("Length.Hours", hours),
        (var hours, var rest) => strings.Get("Length.HoursMinutes", hours, rest),
    };
}
