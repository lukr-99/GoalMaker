package com.goalmaker.app.application.planning

import java.time.LocalDate
import java.time.LocalTime

/**
 * A task as the lists, the detail view and the archive show it. [seriesId] groups a repeating task's
 * occurrences (docs/repeating.md); [completedAt] is the server timestamp of a done task; [goalId] is
 * the goal it serves (docs/goals.md).
 */
data class TaskItem(
    val id: String,
    val title: String,
    val state: TaskState,
    val topPriority: Boolean,
    val createdAt: String,
    val plannedDate: LocalDate? = null,
    val plannedTime: LocalTime? = null,
    val areaId: String? = null,
    val recurrence: String? = null,
    val deleted: Boolean = false,
    val seriesId: String? = null,
    val notes: String = "",
    val deadline: LocalDate? = null,
    val completedAt: String? = null,
    val goalId: String? = null,
    val movedCount: Int = 0,
    val projectId: String? = null,
    val itemType: String = ProjectRules.TASK,
    val boardColumn: String? = null,
    val priority: String = ProjectRules.NORMAL,
    val milestoneId: String? = null,
    val position: Double = 0.0,
    /** Who made it, the owner or Claude; set once when it is made (docs/projects.md). */
    val madeBy: String = ProjectRules.OWNER,
    /** When the owner took this done item off its project's board by hand, or null (docs/projects.md). */
    val boardArchivedAt: String? = null,
    /**
     * Its number in its project, 12 in GM-12, or null until the server has given one; the app never
     * makes one up (docs/projects.md, "Item ids").
     */
    val itemNumber: Int? = null,
    /** Its position on the Focus Board, or null when it is not on the board. */
    val focusPosition: Double? = null,
    /** How long it takes, 5 to 1440 minutes; null when the owner never said (docs/day-dial.md). */
    val durationMinutes: Int? = null,
) {
    /** The day it was finished, by the server's timestamp, or null while it is not done. */
    val completedDay: LocalDate? get() {
        val stamp = completedAt?.takeIf { state == TaskState.DONE && it.length >= 10 } ?: return null
        return runCatching { LocalDate.parse(stamp.take(10)) }.getOrNull()
    }
}
