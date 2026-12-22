package com.goalmaker.app.application.dial

import com.goalmaker.app.application.planning.HabitList
import com.goalmaker.app.application.planning.TaskItem
import com.goalmaker.app.application.planning.TaskList
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.domain.planning.DialRules
import java.time.LocalDate
import java.time.LocalTime

/**
 * Every change the Day Dial makes to tasks and habits (docs/day-dial.md). Each one returns its exact
 * undo, or null when there was nothing to do. A start is a day minute. The methods block on disk, so
 * callers run them off the main thread.
 */
class DialActions(
    private val tasks: TaskList,
    private val habits: HabitList,
    private val startHour: () -> Int,
    /** When the owner wakes: making room never steps a neighbour earlier than this. */
    private val wake: () -> LocalTime,
) {
    /** Puts the task at [start] on [day]: a move, or the scheduling of an untimed one. */
    fun move(id: String, day: LocalDate, start: Int, makeRoom: Boolean): DialChange? {
        val task = tasks.find(id) ?: return null
        val kind = if (task.plannedTime == null) DialChangeKind.SCHEDULED else DialChangeKind.MOVED
        return place(task, kind, day, start, task.durationMinutes, makeRoom)
    }

    /** A new start and length, from dragging one end of a block. */
    fun resize(id: String, day: LocalDate, start: Int, length: Int, makeRoom: Boolean): DialChange? {
        val task = tasks.find(id) ?: return null
        return place(task, DialChangeKind.RESIZED, day, start, length, makeRoom)
    }

    /** A new length, from the card; a timed block keeps its start unless the day ends first. */
    fun setLength(id: String, length: Int?, makeRoom: Boolean): DialChange? {
        val task = tasks.find(id) ?: return null
        val day = task.plannedDate
        val time = task.plannedTime
        if (day == null || time == null) return change(task, DialChangeKind.RESIZED) { tasks.setDuration(id, length) }
        return place(task, DialChangeKind.RESIZED, day, startOf(time), length, makeRoom)
    }

    /** Moves the task to another day, keeping its time: the Tomorrow target, or Today from tomorrow. */
    fun sendTo(id: String, day: LocalDate): DialChange? {
        val task = tasks.find(id) ?: return null
        return change(task, DialChangeKind.SENT) { tasks.schedule(id, day, task.plannedTime) }
    }

    /** Takes the time off and keeps the day. */
    fun untime(id: String): DialChange? {
        val task = tasks.find(id)?.takeIf { it.plannedTime != null } ?: return null
        return change(task, DialChangeKind.UNTIMED) { tasks.schedule(id, task.plannedDate, null) }
    }

    fun complete(id: String): DialChange? {
        val task = tasks.find(id)?.takeIf { it.state == TaskState.OPEN } ?: return null
        return change(task, DialChangeKind.DONE) { tasks.setDone(id, true) }
    }

    fun drop(id: String): DialChange? {
        val task = tasks.find(id)?.takeIf { it.state == TaskState.OPEN } ?: return null
        return change(task, DialChangeKind.DROPPED) { tasks.drop(id) }
    }

    fun setTopPriority(id: String, top: Boolean): DialChange? {
        val task = tasks.find(id) ?: return null
        return change(task, if (top) DialChangeKind.TOP else DialChangeKind.NOT_TOP) { tasks.setTopPriority(id, top) }
    }

    /** One tap on a habit's button: a check toggles, a count adds one, an amount fills its target. */
    fun checkIn(habitId: String, day: LocalDate): DialChange? {
        val habit = habits.find(habitId) ?: return null
        val before = habits.checkinSnapshot(habitId, day)
        if (!habits.tap(habitId, day) && habits.fill(habitId, day) == null) return null
        return DialChange(DialChangeKind.CHECKED_IN, habit.name) { habits.putBackCheckin(habitId, day, before) }
    }

    // One task, remembered before and put back after.
    private fun change(task: TaskItem, kind: DialChangeKind, write: () -> Unit): DialChange? {
        val before = tasks.snapshot(task.id) ?: return null
        write()
        return DialChange(kind, task.title) { tasks.putBack(listOf(before)) }
    }

    // Writes the block where the hand put it, then steps the open neighbours aside.
    private fun place(task: TaskItem, kind: DialChangeKind, day: LocalDate, start: Int, length: Int?, makeRoom: Boolean): DialChange? {
        val before = listOfNotNull(tasks.snapshot(task.id)).toMutableList()
        if (before.isEmpty()) return null
        val hour = startHour()
        val held = DialRules.fit(start, DialRules.length(length), hour)
        if (length != task.durationMinutes) tasks.setDuration(task.id, length)
        tasks.schedule(task.id, day, timeAt(held))
        var stepped = 0
        if (makeRoom && task.state == TaskState.OPEN) {
            val others = tasks.all().filter { it.plannedDate == day && it.plannedTime != null && it.state != TaskState.DROPPED }
            val blocks = others.map { item ->
                val at = startOf(item.plannedTime!!)
                DialRules.Block(item.id, at, at + DialRules.length(item.durationMinutes), item.state == TaskState.DONE)
            }
            val earliest = maxOf(wake().let { it.hour * 60 + it.minute }, hour * 60)
            DialRules.makeRoom(blocks, task.id, earliest, hour * 60 + DialRules.DAY).forEach { (id, at) ->
                tasks.snapshot(id)?.let {
                    before += it
                    tasks.schedule(id, day, timeAt(at))
                    stepped++
                }
            }
        }
        return DialChange(kind, task.title, stepped) { tasks.putBack(before) }
    }

    private fun startOf(time: LocalTime): Int = DialRules.dayMinute(time.hour * 60 + time.minute, startHour())

    private fun timeAt(minute: Int): LocalTime = LocalTime.ofSecondOfDay(DialRules.clockMinute(minute) * 60L)
}
