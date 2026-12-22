package com.goalmaker.app.ui.dial

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.goalmaker.app.application.dial.DialActions
import com.goalmaker.app.application.dial.DialChange
import com.goalmaker.app.application.planning.AreaItem
import com.goalmaker.app.application.planning.AreaList
import com.goalmaker.app.application.planning.EventItem
import com.goalmaker.app.application.planning.EventList
import com.goalmaker.app.application.planning.EventRules
import com.goalmaker.app.application.planning.HabitData
import com.goalmaker.app.application.planning.HabitList
import com.goalmaker.app.application.planning.TaskItem
import com.goalmaker.app.application.planning.TaskList
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.application.settings.SettingsStore
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.domain.planning.PlanningDay
import com.goalmaker.app.ui.habits.HabitBoard
import java.time.LocalDateTime
import java.time.LocalTime
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/**
 * The Day Dial (docs/day-dial.md): the face of today or tomorrow, the card's and the gestures'
 * changes with their undo. Disk work runs on [io]; [clock] is the local time the hand points at.
 */
class DialViewModel(
    tasks: TaskList,
    habits: HabitList,
    events: EventList,
    areas: AreaList,
    private val dial: DialActions,
    private val settings: SettingsStore,
    private val io: CoroutineDispatcher,
    private val clock: () -> LocalDateTime,
) : ViewModel() {

    private data class View(val face: DialFace = DialFace.TODAY, val preview: Int? = null, val picked: String? = null)

    private class Data(val tasks: List<TaskItem>, val habits: HabitData, val events: List<EventItem>, val areas: List<AreaItem>)

    private val view = MutableStateFlow(View())
    private val changes = MutableSharedFlow<DialChange>(extraBufferCapacity = 4)

    /** Every change made here, for the undo. */
    val undo: SharedFlow<DialChange> = changes.asSharedFlow()

    private val ticks = flow {
        while (true) {
            emit(Unit)
            delay(TICK)
        }
    }

    private val data = combine(tasks.watchAll(), habits.watch(), events.watch(), areas.watch(), ::Data).flowOn(io)

    val uiState: StateFlow<DialUiState> = combine(data, view, settings.dayStartHour, settings.dial, ticks) { data, view, startHour, set, _ ->
        val time = clock()
        val today = PlanningDay.of(time, startHour)
        val day = if (view.face == DialFace.TODAY) today else today.plusDays(1)
        fun minute(at: LocalTime) = DialRules.dayMinute(at.hour * 60 + at.minute, startHour)
        val (wake, bed) = DialRules.sleep(set.wake.hour * 60 + set.wake.minute, set.bed.hour * 60 + set.bed.minute, startHour)
        val now = minute(time.toLocalTime())
        val live = data.tasks.filter { !it.deleted && it.state != TaskState.DROPPED }
        val onDay = live.filter { it.plannedDate == day }
        val blocks = onDay.mapNotNull { task ->
            task.plannedTime?.let { DialBlock(task, minute(it), DialRules.length(task.durationMinutes)) }
        }.sortedWith(compareBy({ it.start }, { it.id }))
        val overdue = if (view.face == DialFace.TODAY) {
            live.filter { it.state == TaskState.OPEN && it.plannedDate?.isBefore(day) == true }
        } else {
            emptyList()
        }
        val tray = overdue + onDay.filter { it.plannedTime == null && it.state == TaskState.OPEN }.sortedByDescending { it.topPriority }
        val from = view.preview ?: if (view.face == DialFace.TODAY) now else wake
        val loads = onDay.map { task ->
            DialRules.Load(task.plannedTime?.let(::minute), task.durationMinutes, task.state == TaskState.DONE)
        }
        DialUiState(
            face = view.face,
            day = day,
            loaded = true,
            startHour = startHour,
            settings = set,
            wake = wake,
            bed = bed,
            now = now,
            preview = view.preview,
            blocks = blocks,
            tray = tray,
            habits = HabitBoard.today(data.habits, day),
            events = EventRules.ongoing(data.events, day).map { it.event.title },
            areas = data.areas,
            capacity = DialRules.capacity(loads, from, wake, bed),
            pickedId = view.picked?.takeIf { id -> blocks.any { it.id == id } || tray.any { it.id == id } },
        )
    }.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), DialUiState())

    fun show(face: DialFace) {
        view.value = View(face)
    }

    fun pick(id: String?) {
        view.value = view.value.copy(picked = id)
    }

    fun preview(minute: Int?) {
        view.value = view.value.copy(preview = minute)
    }

    fun move(id: String, start: Int) {
        val state = uiState.value
        act { dial.move(id, state.day, start, state.settings.makeRoom) }
    }

    fun resize(id: String, start: Int, length: Int) {
        val state = uiState.value
        act { dial.resize(id, state.day, start, length, state.settings.makeRoom) }
    }

    fun setLength(id: String, length: Int) {
        val makeRoom = uiState.value.settings.makeRoom
        act { dial.setLength(id, length, makeRoom) }
    }

    /** To the other face's day: Tomorrow from today, Today from tomorrow. */
    fun sendAway(id: String) {
        val state = uiState.value
        val other = if (state.face == DialFace.TODAY) state.day.plusDays(1) else state.day.minusDays(1)
        pick(null)
        act { dial.sendTo(id, other) }
    }

    fun untime(id: String) = act { dial.untime(id) }

    fun complete(id: String) {
        pick(null)
        act { dial.complete(id) }
    }

    fun drop(id: String) {
        pick(null)
        act { dial.drop(id) }
    }

    fun setTopPriority(id: String, top: Boolean) = act { dial.setTopPriority(id, top) }

    fun checkIn(habitId: String) {
        val day = uiState.value.day
        act { dial.checkIn(habitId, day) }
    }

    fun undo(change: DialChange) {
        viewModelScope.launch(io) { change.undo() }
    }

    private fun act(change: () -> DialChange?) {
        viewModelScope.launch { withContext(io) { change() }?.let { changes.emit(it) } }
    }

    private companion object {
        const val TICK = 20_000L
    }
}
