namespace GoalMaker.App.Startup;

/// <summary>Pages a launch switch or link can open.</summary>
public enum AppPage
{
    Today,

    /// <summary>The Day Dial (docs/day-dial.md).</summary>
    Dial,
    Tomorrow,
    Inbox,
    Plan,
    Settings,
    Areas,
    Archive,
    Activity,
    Goals,
    LifeGoals,

    /// <summary>The owner's quotes (docs/quotes.md).</summary>
    Quotes,
    Habits,
    Reviews,
    Stats,
    Wants,
    Tally,
    Projects,
    Calendar,

    /// <summary>Every open task, grouped by area (docs/all-tasks.md).</summary>
    AllTasks,

    /// <summary>One period's guided review; opened from the Reviews page.</summary>
    Review,

    /// <summary>A task's details; opened from a list, never by a launch switch.</summary>
    Task,

    /// <summary>Who made GoalMaker, feedback, data and credits; opened from Settings > About, never by a launch switch.</summary>
    About,
}
