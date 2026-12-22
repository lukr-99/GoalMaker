package com.goalmaker.app.application.dial

import android.app.Application
import com.goalmaker.app.application.planning.AreaList
import com.goalmaker.app.application.planning.HabitDraft
import com.goalmaker.app.application.planning.HabitList
import com.goalmaker.app.application.planning.HabitRules
import com.goalmaker.app.application.planning.NewRows
import com.goalmaker.app.application.planning.ProjectList
import com.goalmaker.app.application.planning.TagList
import com.goalmaker.app.application.planning.TaskList
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.data.replica.TestReplica
import com.goalmaker.app.domain.composer.ComposerParser
import java.time.Instant
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.LocalTime
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config

/** Every change from the Day Dial, and that its undo puts things back exactly (docs/day-dial.md). */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class DialActionsTest {
    private lateinit var test: TestReplica
    private lateinit var tasks: TaskList
    private lateinit var habits: HabitList
    private lateinit var dial: DialActions

    private val today = LocalDate.parse("2026-09-18")
    private val tomorrow = today.plusDays(1)

    @Before
    fun setUp() {
        test = TestReplica()
        val rows = NewRows(test.catalog, { TestReplica.OWNER }, { Instant.parse("2026-09-18T12:00:00Z") })
        tasks = TaskList(test.replica, rows, AreaList(test.replica, rows, listOf("violet"), {}), TagList(test.replica, rows, {}), ProjectList(test.replica, rows, {}), {}) { today }
        habits = HabitList(test.replica, rows, {})
        dial = DialActions(tasks, habits, { 4 }, { LocalTime.of(7, 0) })
    }

    @After
    fun tearDown() = test.close()

    private fun add(line: String) = tasks.add(ComposerParser.parse(line, LocalDateTime.parse("2026-09-18T09:00")))!!

    private fun time(id: String) = tasks.find(id)!!.plannedTime

    @Test
    fun `a move steps neighbours aside and one undo puts every block back`() {
        val moved = add("Write today 09:00 1h")
        val inTheWay = add("Call today 11:00 30m")

        val change = dial.move(moved.id, today, 10 * 60 + 30, makeRoom = true)!!

        assertEquals(DialChangeKind.MOVED, change.kind)
        assertEquals(1, change.stepped)
        assertEquals(LocalTime.of(10, 30), time(moved.id))
        assertEquals(LocalTime.of(11, 30), time(inTheWay.id))
        change.undo()
        assertEquals(LocalTime.of(9, 0), time(moved.id))
        assertEquals(LocalTime.of(11, 0), time(inTheWay.id))
    }

    @Test
    fun `making room never steps a neighbour earlier than waking`() {
        val moved = add("Write today 09:00 1h")
        val early = add("Call today 07:00 30m")

        val change = dial.move(moved.id, today, 7 * 60 + 15, makeRoom = true)!!

        assertEquals(0, change.stepped)
        assertEquals(LocalTime.of(7, 0), time(early.id))
    }

    @Test
    fun `without making room the neighbour stays`() {
        val moved = add("Write today 09:00 1h")
        val inTheWay = add("Call today 11:00 30m")

        assertEquals(0, dial.move(moved.id, today, 11 * 60, makeRoom = false)!!.stepped)
        assertEquals(LocalTime.of(11, 0), time(inTheWay.id))
    }

    @Test
    fun `after midnight keeps the planning day and a clock time`() {
        val task = add("Read today")

        val change = dial.move(task.id, today, 25 * 60 + 30, makeRoom = true)!!

        assertEquals(DialChangeKind.SCHEDULED, change.kind)
        assertEquals(today, tasks.find(task.id)!!.plannedDate)
        assertEquals(LocalTime.of(1, 30), time(task.id))
        change.undo()
        assertNull(time(task.id))
    }

    @Test
    fun `sending to tomorrow and back restores the day and the move count`() {
        val task = add("Gym today 18:00")

        val change = dial.sendTo(task.id, tomorrow)!!

        assertEquals(tomorrow, tasks.find(task.id)!!.plannedDate)
        assertEquals(1, tasks.find(task.id)!!.movedCount)
        assertEquals(LocalTime.of(18, 0), time(task.id))
        change.undo()
        assertEquals(today, tasks.find(task.id)!!.plannedDate)
        assertEquals(0, tasks.find(task.id)!!.movedCount)
    }

    @Test
    fun `a new length, no time and top priority all undo`() {
        val task = add("Plan today 10:00")

        val length = dial.setLength(task.id, 90, makeRoom = true)!!
        assertEquals(90, tasks.find(task.id)!!.durationMinutes)
        length.undo()
        assertNull(tasks.find(task.id)!!.durationMinutes)

        val untimed = dial.untime(task.id)!!
        assertNull(time(task.id))
        untimed.undo()
        assertEquals(LocalTime.of(10, 0), time(task.id))

        val top = dial.setTopPriority(task.id, true)!!
        top.undo()
        assertEquals(false, tasks.find(task.id)!!.topPriority)
    }

    @Test
    fun `undoing done takes back the next occurrence of a repeating task`() {
        val task = add("Stretch every day today 08:00")

        val done = dial.complete(task.id)!!
        assertEquals(1, tasks.all().count { it.state == TaskState.OPEN })
        done.undo()

        val open = tasks.all().filter { it.state == TaskState.OPEN }
        assertEquals(listOf(task.id), open.map { it.id })
        assertNull(tasks.find(task.id)!!.completedAt)
    }

    @Test
    fun `dropping undoes too`() {
        val task = add("Maybe today")

        dial.drop(task.id)!!.undo()

        assertEquals(TaskState.OPEN, tasks.find(task.id)!!.state)
    }

    @Test
    fun `a check-in undoes to what was there before`() {
        val walk = habits.add(HabitDraft("Walk", today))!!
        val water = habits.add(HabitDraft("Water", today, measure = HabitRules.COUNT, target = 8.0))!!

        dial.checkIn(walk.id, today)!!.undo()
        assertEquals(0, habits.read().checkinsOf(walk.id).count { !it.deleted })

        dial.checkIn(water.id, today)
        dial.checkIn(water.id, today)!!.undo()
        assertEquals(1.0, habits.read().checkinsOf(water.id).single().value, 1e-9)
    }
}
