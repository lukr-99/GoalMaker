package com.goalmaker.app.ui.dial

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.detectDragGesturesAfterLongPress
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Check
import androidx.compose.material.icons.outlined.EditCalendar
import androidx.compose.material.icons.outlined.Event
import androidx.compose.material3.Button
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarDuration
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.SnackbarResult
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.compositeOver
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.LayoutCoordinates
import androidx.compose.ui.layout.boundsInRoot
import androidx.compose.ui.layout.findRootCoordinates
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.platform.LocalResources
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.CustomAccessibilityAction
import androidx.compose.ui.semantics.LiveRegionMode
import androidx.compose.ui.semantics.customActions
import androidx.compose.ui.semantics.liveRegion
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.semantics.stateDescription
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.TaskItem
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.domain.planning.DayLight
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.ui.components.AppSnackbarHost
import com.goalmaker.app.ui.components.ConfettiBurst
import com.goalmaker.app.ui.components.ScreenTitle
import com.goalmaker.app.ui.components.rememberTickSound
import com.goalmaker.app.ui.composer.lengthLabel
import com.goalmaker.app.ui.habits.HabitRow
import com.goalmaker.app.ui.nav.PlaceNavigationIcon
import com.goalmaker.app.ui.theme.AppTheme

/**
 * The Day Dial on a phone (docs/day-dial.md): the ring on top, then habit buttons, the tray and
 * every block as a row. The picked task's card and the drop targets come up from the bottom.
 */
@OptIn(ExperimentalMaterial3Api::class, ExperimentalLayoutApi::class)
@Composable
fun DialScreen(
    viewModel: DialViewModel,
    onOpenTask: (String) -> Unit,
    onOpenPlan: () -> Unit,
    actions: @Composable () -> Unit,
    onBack: (() -> Unit)? = null,
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    val colors = AppTheme.colors
    val resources = LocalResources.current
    val haptics = LocalHapticFeedback.current
    val tick = rememberTickSound()
    val sound = AppTheme.completionSound
    val reduced = AppTheme.reduceMotion
    val snackbars = remember { SnackbarHostState() }
    var drag by remember { mutableStateOf<DialDrag?>(null) }
    var over by remember { mutableStateOf<DialRules.Release?>(null) }
    var ring by remember { mutableStateOf<LayoutCoordinates?>(null) }
    var away by remember { mutableStateOf(Rect.Zero) }
    var noTime by remember { mutableStateOf(Rect.Zero) }
    var bursts by remember { mutableIntStateOf(0) }

    LaunchedEffect(viewModel) {
        viewModel.undo.collect { change ->
            val message = resources.getString(DialMessages.of(change.kind), change.title)
            val result = snackbars.showSnackbar(message, resources.getString(R.string.lists_undo), duration = SnackbarDuration.Short)
            if (result == SnackbarResult.ActionPerformed) viewModel.undo(change)
        }
    }

    // The light of the hand's hour, cut down until text still reads (docs/day-dial.md).
    val light = remember(state.hand, colors) {
        val sky = DayLight.sky(state.hand)
        fun rgb(color: Color) = color.toArgb() and 0xFFFFFF
        val tint = (sky.red shl 16) or (sky.green shl 8) or sky.blue
        val alpha = DayLight.safeAlpha(tint, sky.alpha, listOf(rgb(colors.background)), listOf(rgb(colors.text), rgb(colors.textMuted)))
        Color(sky.red, sky.green, sky.blue).copy(alpha = alpha.toFloat()).compositeOver(colors.background)
    }

    fun complete(id: String) {
        if (sound) tick()
        if (!reduced) bursts++
        viewModel.complete(id)
    }

    fun dragged(next: DialDrag, point: Offset) {
        val target = when {
            next.kind == DialDragKind.START || next.kind == DialDragKind.END || !next.moved -> null
            away.contains(point) -> DialRules.Release.TOMORROW
            next.kind == DialDragKind.MOVE && noTime.contains(point) -> DialRules.Release.UNTIME
            else -> null
        }
        if (target != over && target != null) haptics.performHapticFeedback(HapticFeedbackType.SegmentTick)
        over = target
        drag = next
    }

    fun dropped(last: DialDrag) {
        val target = over
        val edge = when (last.kind) {
            DialDragKind.START -> DialRules.Edge.START
            DialDragKind.END -> DialRules.Edge.END
            DialDragKind.MOVE, DialDragKind.NEW -> null
        }
        drag = null
        over = null
        away = Rect.Zero
        noTime = Rect.Zero
        when (DialRules.release(last.moved, edge = edge, over = target)) {
            DialRules.Release.MOVE -> if (last.kind != DialDragKind.NEW || last.onRing) viewModel.move(last.id, last.start)
            DialRules.Release.RESIZE -> viewModel.resize(last.id, last.start, last.length)
            DialRules.Release.TOMORROW -> viewModel.sendAway(last.id)
            DialRules.Release.UNTIME -> viewModel.untime(last.id)
            DialRules.Release.NONE, DialRules.Release.COMPLETE -> viewModel.pick(last.id)
        }
    }

    // A tray task held and dragged: a ghost on the ring under the finger.
    fun trayDrag(task: TaskItem, point: Offset, moved: Boolean) {
        val coordinates = ring?.takeIf { it.isAttached } ?: return
        val g = DialGeometry(coordinates.size)
        val local = coordinates.localPositionOf(coordinates.findRootCoordinates(), point)
        val onRing = g.radius(local) in 200f..DialGeometry.EXTENT + 20f
        val length = DialRules.length(task.durationMinutes)
        val start = DialRules.fit(DialRules.snap(g.minute(local, state.startHour).toDouble(), state.settings.snap), length, state.startHour)
        dragged(DialDrag(task.id, DialDragKind.NEW, start, length, start.toFloat(), moved, onRing), point)
    }

    val areaById = state.areas.associateBy { it.id }
    val palette = AppTheme.areaColors
    fun colorOf(task: TaskItem): Color {
        val area = task.areaId?.let(areaById::get)
        return palette.firstOrNull { it.id == area?.colorId }?.let(colors::areaContent) ?: colors.primary
    }

    Box(Modifier.fillMaxSize()) {
        Scaffold(
            containerColor = light,
            topBar = {
                TopAppBar(
                    title = { ScreenTitle(stringResource(R.string.dial_title)) },
                    navigationIcon = { PlaceNavigationIcon(onBack) {} },
                    actions = { actions() },
                    colors = TopAppBarDefaults.topAppBarColors(containerColor = light),
                )
            },
        ) { padding ->
            LazyColumn(
                contentPadding = PaddingValues(start = 16.dp, end = 16.dp, bottom = if (state.picked != null) 320.dp else 24.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp),
                horizontalAlignment = Alignment.CenterHorizontally,
                modifier = Modifier.fillMaxSize().padding(padding),
            ) {
                item(key = "face") {
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
                        FilterChip(state.face == DialFace.TODAY, { viewModel.show(DialFace.TODAY) }, { Text(stringResource(R.string.lists_today)) })
                        FilterChip(state.face == DialFace.TOMORROW, { viewModel.show(DialFace.TOMORROW) }, { Text(stringResource(R.string.lists_tomorrow)) })
                    }
                }
                if (state.events.isNotEmpty()) item(key = "events") {
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Outlined.Event, contentDescription = null, tint = colors.textMuted, modifier = Modifier.size(18.dp))
                        Text(stringResource(R.string.dial_going_on, state.events.joinToString(", ")), color = colors.textMuted, maxLines = 2)
                    }
                }
                item(key = "ring") {
                    val held = drag
                    DialRing(
                        state = state,
                        // Over a drop target the ring shows the block where it was: the drop saves no time.
                        drag = if (over == null) held else held?.copy(moved = false),
                        ghostColor = held?.let { d -> state.tray.firstOrNull { it.id == d.id }?.let(::colorOf) } ?: colors.primary,
                        blockColor = { colorOf(it.task) },
                        onPick = viewModel::pick,
                        onTapEmpty = { minute ->
                            val armed = state.tray.firstOrNull { it.id == state.pickedId }
                            if (armed != null) {
                                viewModel.move(armed.id, minute)
                            } else {
                                viewModel.pick(null)
                            }
                        },
                        onPreview = viewModel::preview,
                        onDrag = ::dragged,
                        onDragEnd = ::dropped,
                        onCoordinates = { ring = it },
                        modifier = Modifier.widthIn(max = 440.dp),
                    ) {
                        val target = when (over) {
                            DialRules.Release.TOMORROW -> if (state.face == DialFace.TODAY) R.string.lists_tomorrow else R.string.lists_today
                            DialRules.Release.UNTIME -> R.string.dial_no_time
                            else -> null
                        }
                        Centre(state, held, target?.let { stringResource(it) })
                    }
                }
                if (state.face == DialFace.TOMORROW) item(key = "plan") {
                    Button(onClick = onOpenPlan, modifier = Modifier.heightIn(min = 48.dp)) {
                        Icon(Icons.Outlined.EditCalendar, contentDescription = null, modifier = Modifier.padding(end = 8.dp))
                        Text(stringResource(R.string.plan_title))
                    }
                }
                if (state.face == DialFace.TODAY && state.habits.isNotEmpty()) item(key = "habits") {
                    FlowRow(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                        state.habits.forEach { row ->
                            HabitButton(row) {
                                haptics.performHapticFeedback(HapticFeedbackType.ToggleOn)
                                viewModel.checkIn(row.habit.id)
                            }
                        }
                    }
                }
                item(key = "tray-header") { Header(stringResource(R.string.dial_no_time_header, state.tray.size)) }
                item(key = "tray") {
                    if (state.tray.isEmpty()) {
                        Text(stringResource(R.string.dial_tray_empty), color = colors.textMuted, modifier = Modifier.fillMaxWidth())
                    } else {
                        FlowRow(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                            state.tray.forEach { task ->
                                key(task.id) {
                                    TrayChip(
                                        task = task,
                                        overdue = task.plannedDate?.isBefore(state.day) == true,
                                        picked = task.id == state.pickedId,
                                        colour = colorOf(task),
                                        onPick = { viewModel.pick(if (task.id == state.pickedId) null else task.id) },
                                        onLift = { haptics.performHapticFeedback(HapticFeedbackType.LongPress) },
                                        onDrag = { point, moved -> trayDrag(task, point, moved) },
                                        onDragEnd = { drag?.takeIf { it.id == task.id }?.let(::dropped) },
                                        onDragCancel = { drag?.takeIf { it.id == task.id }?.let { dropped(it.copy(moved = false)) } },
                                    )
                                }
                            }
                        }
                    }
                }
                if (state.blocks.isNotEmpty()) item(key = "blocks-header") { Header(stringResource(R.string.dial_timed_header)) }
                items(state.blocks, key = { it.id }) { block ->
                    BlockRow(
                        block = block,
                        state = state,
                        colour = colorOf(block.task),
                        onPick = { viewModel.pick(block.id) },
                        onDone = { complete(block.id) },
                        onMove = { start -> viewModel.move(block.id, start) },
                        onResize = { length -> viewModel.setLength(block.id, length) },
                        onSendAway = { viewModel.sendAway(block.id) },
                        onUntime = { viewModel.untime(block.id) },
                        onOpen = { onOpenTask(block.id) },
                        onTop = { viewModel.setTopPriority(block.id, !block.task.topPriority) },
                        onDrop = { viewModel.drop(block.id) },
                    )
                }
            }
        }
        val dragging = drag?.takeIf { it.kind == DialDragKind.MOVE || it.kind == DialDragKind.NEW }
        if (dragging != null) {
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp), modifier = Modifier.align(Alignment.BottomCenter).padding(12.dp)) {
                DropTarget(
                    stringResource(if (state.face == DialFace.TODAY) R.string.lists_tomorrow else R.string.lists_today),
                    over == DialRules.Release.TOMORROW,
                    Modifier.weight(1f).onGloballyPositioned { away = it.boundsInRoot() },
                )
                if (dragging.kind == DialDragKind.MOVE) {
                    DropTarget(
                        stringResource(R.string.dial_no_time),
                        over == DialRules.Release.UNTIME,
                        Modifier.weight(1f).onGloballyPositioned { noTime = it.boundsInRoot() },
                    )
                }
            }
        }
        // Above the card, so Undo stays in reach while a task is picked.
        Column(Modifier.align(Alignment.BottomCenter).widthIn(max = 560.dp), horizontalAlignment = Alignment.CenterHorizontally) {
            if (dragging == null) AppSnackbarHost(snackbars)
            if (dragging == null) DialCard(
                state = state,
                onDone = ::complete,
                onMove = viewModel::move,
                onLength = viewModel::setLength,
                onSendAway = viewModel::sendAway,
                onUntime = viewModel::untime,
                onTopPriority = viewModel::setTopPriority,
                onDrop = viewModel::drop,
                onOpen = onOpenTask,
                onClose = { viewModel.pick(null) },
            )
        }
        if (bursts > 0) key(bursts) { ConfettiBurst(onFinished = { bursts = 0 }) }
    }
}

// The middle of the ring: the block in the hand, the picked task, or how full the day is.
@Composable
private fun Centre(state: DialUiState, drag: DialDrag?, target: String?) {
    val colors = AppTheme.colors
    val picked = state.picked
    Column(horizontalAlignment = Alignment.CenterHorizontally, modifier = Modifier.widthIn(max = 180.dp).semantics { liveRegion = LiveRegionMode.Polite }) {
        val big = MaterialTheme.typography.headlineSmall
        val small = MaterialTheme.typography.bodyMedium
        when {
            target != null -> Text(target, style = big, color = colors.text)
            drag != null && (drag.kind != DialDragKind.NEW || drag.onRing) -> {
                Text(DialLabels.time(drag.start), style = big, color = colors.text)
                Text(stringResource(R.string.dial_until, DialLabels.time(drag.start + drag.length), lengthLabel(drag.length)), style = small, color = colors.textMuted)
            }
            picked != null -> {
                Text(picked.title, style = MaterialTheme.typography.titleMedium, color = colors.text, textAlign = TextAlign.Center, maxLines = 3, overflow = TextOverflow.Ellipsis)
                state.pickedBlock?.let { Text(DialLabels.time(it.start), style = small, color = colors.textMuted) }
            }
            else -> {
                if (state.face == DialFace.TODAY) Text(DialLabels.time(state.hand), style = small, color = colors.textMuted)
                Text(
                    DialLabels.overOrFree(state.capacity),
                    style = big,
                    fontWeight = FontWeight.Bold,
                    color = if (state.capacity.over > 0) colors.danger else colors.text,
                    textAlign = TextAlign.Center,
                )
                if (state.capacity.waiting > 0) Text(stringResource(R.string.dial_waiting, state.capacity.waiting), style = small, color = colors.textMuted)
                if (state.capacity.bookedTwice > 0) {
                    Text(stringResource(R.string.dial_booked_twice, lengthLabel(state.capacity.bookedTwice)), style = small, color = colors.danger, textAlign = TextAlign.Center)
                }
            }
        }
    }
}

@Composable
private fun Header(text: String) {
    Text(text, style = MaterialTheme.typography.titleSmall, color = AppTheme.colors.textMuted, modifier = Modifier.fillMaxWidth().padding(top = 4.dp))
}

@Composable
private fun HabitButton(row: HabitRow, onClick: () -> Unit) {
    val colors = AppTheme.colors
    val value = row.habit.target?.let { "${amount(row.value)}/${amount(it)}" }
    val stateText = stringResource(if (row.done) R.string.dial_done else R.string.dial_not_done)
    Surface(
        onClick = onClick,
        enabled = row.canCheckIn,
        color = if (row.done) colors.primary else colors.surface,
        contentColor = if (row.done) colors.onPrimary else colors.text,
        border = if (row.done) null else BorderStroke(1.dp, colors.outline),
        shape = MaterialTheme.shapes.large,
        modifier = Modifier.heightIn(min = 52.dp).semantics { stateDescription = stateText },
    ) {
        Row(Modifier.padding(horizontal = 16.dp, vertical = 14.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            if (row.done) Icon(Icons.Outlined.Check, contentDescription = null, modifier = Modifier.size(20.dp))
            Text(listOfNotNull(row.habit.emoji, row.habit.name, value).joinToString(" "), style = MaterialTheme.typography.titleSmall)
        }
    }
}

private fun amount(value: Double): String = if (value % 1.0 == 0.0) value.toLong().toString() else value.toString()

@Composable
private fun TrayChip(
    task: TaskItem,
    overdue: Boolean,
    picked: Boolean,
    colour: Color,
    onPick: () -> Unit,
    onLift: () -> Unit,
    onDrag: (Offset, Boolean) -> Unit,
    onDragEnd: () -> Unit,
    onDragCancel: () -> Unit,
) {
    val colors = AppTheme.colors
    var coordinates by remember { mutableStateOf<LayoutCoordinates?>(null) }
    val drag by rememberUpdatedState(onDrag)
    val end by rememberUpdatedState(onDragEnd)
    val lift by rememberUpdatedState(onLift)
    val cancel by rememberUpdatedState(onDragCancel)
    Surface(
        color = colors.surface,
        contentColor = colors.text,
        shape = MaterialTheme.shapes.large,
        border = BorderStroke(if (picked) 3.dp else 1.dp, if (picked) colors.primary else colors.outline),
        modifier = Modifier
            .heightIn(min = 48.dp)
            .onGloballyPositioned { coordinates = it }
            .clickable(onClick = onPick)
            .pointerInput(task.id) {
                var travelled = 0f
                detectDragGesturesAfterLongPress(
                    onDragStart = { start ->
                        travelled = 0f
                        lift()
                        coordinates?.let { drag(it.localToRoot(start), false) }
                    },
                    onDrag = { change, amount ->
                        change.consume()
                        travelled += amount.getDistance()
                        coordinates?.let { drag(it.localToRoot(change.position), travelled > viewConfiguration.touchSlop) }
                    },
                    onDragEnd = { end() },
                    onDragCancel = { cancel() },
                )
            },
    ) {
        Row(Modifier.padding(horizontal = 14.dp, vertical = 12.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            Surface(color = colour, shape = CircleShape, modifier = Modifier.size(10.dp)) {}
            Text(task.title, maxLines = 1, overflow = TextOverflow.Ellipsis, modifier = Modifier.widthIn(max = 220.dp))
            task.durationMinutes?.let { Text(lengthLabel(it), color = colors.textMuted, style = MaterialTheme.typography.labelMedium) }
            if (overdue) Text(stringResource(R.string.dial_overdue), color = colors.danger, style = MaterialTheme.typography.labelMedium)
        }
    }
}

// Every block is also a row, with the card's actions for a screen reader (docs/day-dial.md).
@Composable
private fun BlockRow(
    block: DialBlock,
    state: DialUiState,
    colour: Color,
    onPick: () -> Unit,
    onDone: () -> Unit,
    onMove: (Int) -> Unit,
    onResize: (Int) -> Unit,
    onSendAway: () -> Unit,
    onUntime: () -> Unit,
    onOpen: () -> Unit,
    onTop: () -> Unit,
    onDrop: () -> Unit,
) {
    val colors = AppTheme.colors
    val done = block.task.state == TaskState.DONE
    val step = state.settings.snap
    fun action(label: String, run: () -> Unit) = CustomAccessibilityAction(label) {
        run()
        true
    }
    val acts = if (done) {
        listOf(action(stringResource(R.string.dial_open), onOpen))
    } else {
        listOf(
            action(stringResource(R.string.dial_done_action), onDone),
            action(stringResource(R.string.dial_earlier)) { onMove(block.start - step) },
            action(stringResource(R.string.dial_later)) { onMove(block.start + step) },
            action(stringResource(R.string.dial_longer)) { onResize(block.length + step) },
            action(stringResource(R.string.dial_shorter)) { onResize(maxOf(DialRules.MIN_LENGTH, block.length - step)) },
            action(stringResource(if (state.face == DialFace.TODAY) R.string.lists_tomorrow else R.string.lists_today), onSendAway),
            action(stringResource(R.string.dial_no_time), onUntime),
            action(stringResource(R.string.dial_open), onOpen),
            action(stringResource(if (block.task.topPriority) R.string.dial_not_top else R.string.dial_top), onTop),
            action(stringResource(R.string.dial_drop), onDrop),
        )
    }
    val spoken = if (done) stringResource(R.string.dial_done) else ""
    Surface(
        onClick = onPick,
        color = colors.surface,
        contentColor = colors.text,
        shape = MaterialTheme.shapes.large,
        border = if (block.id == state.pickedId) BorderStroke(3.dp, colors.primary) else null,
        modifier = Modifier.fillMaxWidth().heightIn(min = 56.dp).semantics(mergeDescendants = true) {
            customActions = acts
            stateDescription = spoken
        },
    ) {
        Row(Modifier.padding(horizontal = 14.dp, vertical = 10.dp), verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            Surface(color = colour, shape = MaterialTheme.shapes.small, modifier = Modifier.size(width = 6.dp, height = 36.dp)) {}
            Column(Modifier.weight(1f)) {
                Text(
                    block.task.title,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis,
                    textDecoration = if (done) TextDecoration.LineThrough else null,
                    color = if (done) colors.textMuted else colors.text,
                )
                Text(DialLabels.span(block.start, block.length), style = MaterialTheme.typography.bodySmall, color = colors.textMuted)
            }
            if (done) Icon(Icons.Outlined.Check, contentDescription = null, tint = colors.textMuted)
        }
    }
}

@Composable
private fun DropTarget(label: String, over: Boolean, modifier: Modifier = Modifier) {
    val colors = AppTheme.colors
    Surface(
        color = if (over) colors.accent else colors.surface,
        contentColor = if (over) colors.onAccent else colors.text,
        border = BorderStroke(2.dp, colors.accent),
        shape = MaterialTheme.shapes.extraLarge,
        shadowElevation = 8.dp,
        modifier = modifier.height(96.dp),
    ) {
        Box(contentAlignment = Alignment.Center) { Text(label, style = MaterialTheme.typography.titleLarge) }
    }
}
