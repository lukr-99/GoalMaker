using System.Text.Json.Nodes;

namespace GoalMaker.Core.Planning;

/// <summary>Task rows as they were before a change, so it can be undone exactly (docs/day-dial.md, "Undo").</summary>
public sealed record TaskSnapshot(IReadOnlyList<JsonObject> Rows)
{
    /// <summary>What the dial changes, and so what an undo puts back.</summary>
    public static readonly IReadOnlyList<string> Columns =
        ["planned_date", "planned_time", "duration_minutes", "moved_count", "status", "completed_at", "top_priority", "board_column", "board_archived_at", "deleted_at"];
}
