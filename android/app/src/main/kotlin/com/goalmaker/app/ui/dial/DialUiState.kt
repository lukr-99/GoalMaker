package com.goalmaker.app.ui.dial

import com.goalmaker.app.application.planning.AreaItem
import com.goalmaker.app.application.planning.TaskItem
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.domain.settings.DialSettings
import com.goalmaker.app.ui.habits.HabitRow
import java.time.LocalDate

/** One face of the Day Dial (docs/day-dial.md). Minutes are day minutes. */
data class DialUiState(
    val face: DialFace = DialFace.TODAY,
    val day: LocalDate = LocalDate.MIN,
    val loaded: Boolean = false,
    val startHour: Int = 4,
    val settings: DialSettings = DialSettings.DEFAULT,
    val wake: Int = 7 * 60,
    val bed: Int = 23 * 60,
    val now: Int = 12 * 60,
    /** The minute the hand was dragged to, or null when it points at now. */
    val preview: Int? = null,
    val blocks: List<DialBlock> = emptyList(),
    val tray: List<TaskItem> = emptyList(),
    val habits: List<HabitRow> = emptyList(),
    val events: List<String> = emptyList(),
    val areas: List<AreaItem> = emptyList(),
    val capacity: DialRules.Capacity = DialRules.Capacity(0, 0, 0, 0, 0),
    val pickedId: String? = null,
) {
    /** The time the light, the past shading and the over line read: the preview, or now on today. */
    val hand: Int get() = preview ?: if (face == DialFace.TODAY) now else wake
    val pickedBlock: DialBlock? get() = blocks.firstOrNull { it.id == pickedId }
    val picked: TaskItem? get() = pickedBlock?.task ?: tray.firstOrNull { it.id == pickedId }
}
