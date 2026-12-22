package com.goalmaker.app.ui.dial

import com.goalmaker.app.application.planning.TaskItem
import com.goalmaker.app.domain.planning.DialRules

/** A timed task as an arc: [start] is a day minute, [length] the minutes it is drawn as. */
data class DialBlock(val task: TaskItem, val start: Int, val length: Int) {
    val id: String get() = task.id
    val end: Int get() = start + length

    fun rules(done: Boolean) = DialRules.Block(id, start, end, done)
}
