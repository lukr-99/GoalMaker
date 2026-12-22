package com.goalmaker.app.ui.dial

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.snap
import androidx.compose.animation.core.spring
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.AwaitPointerEventScope
import androidx.compose.ui.input.pointer.PointerInputChange
import androidx.compose.ui.input.pointer.PointerInputScope
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.input.pointer.positionChange
import androidx.compose.ui.layout.LayoutCoordinates
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.drawText
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.ui.theme.AppTheme
import kotlin.math.abs

/**
 * The 24 hour ring (docs/day-dial.md): noon at the top, arcs for timed tasks, dots for habits, the
 * hand, and the gestures of the phone. Tap picks, hold lifts, an end of the picked arc changes its
 * length, and dragging the hand previews another time. [center] is written in the middle.
 */
@Composable
fun DialRing(
    state: DialUiState,
    drag: DialDrag?,
    ghostColor: Color,
    blockColor: (DialBlock) -> Color,
    onPick: (String?) -> Unit,
    onTapEmpty: (Int) -> Unit,
    onPreview: (Int?) -> Unit,
    onDrag: (DialDrag, Offset) -> Unit,
    onDragEnd: (DialDrag) -> Unit,
    onCoordinates: (LayoutCoordinates) -> Unit,
    modifier: Modifier = Modifier,
    center: @Composable () -> Unit,
) {
    val colors = AppTheme.colors
    val reduced = AppTheme.reduceMotion
    val haptics = LocalHapticFeedback.current
    val measurer = rememberTextMeasurer()
    val numberStyle = MaterialTheme.typography.labelSmall.copy(color = colors.textMuted)

    // While a block is held the others show where they would step to.
    val shown = remember(state.blocks, drag, state.settings.makeRoom, state.startHour, state.wake) { preview(state, drag) }
    val lanes = remember(shown) { DialRules.lanes(shown.map { it.rules(it.task.state == TaskState.DONE) }) }
    val booked = remember(shown) { DialRules.booked(shown.filter { it.task.state == TaskState.OPEN }.map { it.rules(false) }) }

    val animated = shown.map { block ->
        key(block.id) {
            val spec = if (reduced || drag?.id == block.id) snap<Float>() else spring(dampingRatio = 0.74f, stiffness = 260f)
            val start = animateFloatAsState(block.start.toFloat(), spec, label = "start")
            val length = animateFloatAsState(block.length.toFloat(), spec, label = "length")
            Triple(block, start, length)
        }
    }

    // The gestures outlive a recomposition, so they read the newest of everything.
    val latest by rememberUpdatedState(state)
    val latestLanes by rememberUpdatedState(lanes)
    val pick by rememberUpdatedState(onPick)
    val tapEmpty by rememberUpdatedState(onTapEmpty)
    val previewAt by rememberUpdatedState(onPreview)
    val dragTo by rememberUpdatedState(onDrag)
    val dragEnd by rememberUpdatedState(onDragEnd)
    var coordinates by remember { mutableStateOf<LayoutCoordinates?>(null) }
    val description = stringResource(R.string.dial_ring_description, state.blocks.size, state.tray.size)

    Box(modifier.fillMaxWidth().aspectRatio(1f), contentAlignment = Alignment.Center) {
        Canvas(
            Modifier
                .fillMaxWidth()
                .aspectRatio(1f)
                .onGloballyPositioned {
                    coordinates = it
                    onCoordinates(it)
                }
                .semantics { contentDescription = description }
                .pointerInput(Unit) {
                    ringGestures(
                        state = { latest },
                        lanes = { latestLanes },
                        root = { coordinates?.localToRoot(it) ?: it },
                        onLift = { haptics.performHapticFeedback(HapticFeedbackType.LongPress) },
                        onPick = { pick(it) },
                        onTapEmpty = { tapEmpty(it) },
                        onPreview = { previewAt(it) },
                        onDrag = { next, point -> dragTo(next, point) },
                        onDragEnd = { dragEnd(it) },
                    )
                },
        ) {
            val g = DialGeometry(IntSize(size.width.toInt(), size.height.toInt()))
            val inner = DialRules.INNER.toFloat()
            val outer = DialRules.OUTER.toFloat()
            val dayStart = state.startHour * 60f

            arc(g, inner, outer, 0f, DialRules.DAY.toFloat(), colors.surfaceVariant)
            // Asleep: from bed to waking the next morning.
            val night = if (colors.isDark) Color.Black.copy(alpha = 0.4f) else colors.text.copy(alpha = 0.12f)
            arc(g, inner, outer, state.bed.toFloat(), (DialRules.DAY - (state.bed - state.wake)).toFloat(), night)

            animated.forEach { (block, startState, lengthState) ->
                val lane = lanes[block.id] ?: return@forEach
                val (from, to) = g.lane(lane)
                val start = startState.value
                val length = lengthState.value
                val done = block.task.state == TaskState.DONE
                val grow = if (drag?.id == block.id) 10f else 0f
                val gap = minOf(2f, length / 8f)
                arc(g, from - grow, to + grow, start + gap, length - gap * 2, blockColor(block).copy(alpha = if (done) 0.35f else 1f))
                if (block.task.topPriority && !done) arc(g, to + grow - 7f, to + grow, start + gap, length - gap * 2, colors.accent)
                if (block.id == state.pickedId) {
                    arc(g, from - grow - 8f, from - grow - 2f, start, length, colors.text)
                    arc(g, to + grow + 2f, to + grow + 8f, start, length, colors.text)
                    if (!done) {
                        listOf(start, start + length).forEach { at ->
                            val point = g.point(at, (from + to) / 2)
                            drawCircle(colors.background, radius = 9.dp.toPx(), center = point)
                            drawCircle(colors.text, radius = 9.dp.toPx(), center = point, style = Stroke(3.dp.toPx()))
                        }
                    }
                }
                if (done) drawCircle(colors.text, radius = 3.dp.toPx(), center = g.point(start + length / 2, (from + to) / 2))
            }
            if (drag != null && drag.kind == DialDragKind.NEW && drag.onRing) {
                arc(g, inner - 10f, outer + 10f, drag.start.toFloat(), drag.length.toFloat(), ghostColor.copy(alpha = 0.7f))
            }
            booked.forEach { arc(g, outer + 10f, outer + 17f, it.start.toFloat(), (it.end - it.start).toFloat(), colors.danger) }

            // What is behind the hand.
            val hand = state.hand
            if (state.face == DialFace.TODAY) {
                arc(g, inner, outer, dayStart, (hand - dayStart).coerceAtLeast(0f), colors.background.copy(alpha = 0.45f))
            }
            // The seam, where the day ends.
            drawLine(colors.outline, g.point(dayStart, inner - 14f), g.point(dayStart, outer + 14f), strokeWidth = 2.dp.toPx())

            for (hour in 0 until 24 step 3) {
                val text = measurer.measure("%02d".format(hour), numberStyle)
                val point = g.point(hour * 60f, DialGeometry.NUMBERS)
                drawText(text, topLeft = point - Offset(text.size.width / 2f, text.size.height / 2f))
            }

            state.habits.forEach { row ->
                val at = row.habit.remindAt ?: return@forEach
                val point = g.point(DialRules.dayMinute(at.hour * 60 + at.minute, state.startHour).toFloat(), DialGeometry.HABIT)
                if (row.done) {
                    drawCircle(colors.primary, radius = 5.dp.toPx(), center = point)
                } else {
                    drawCircle(colors.primary, radius = 4.dp.toPx(), center = point, style = Stroke(2.dp.toPx()))
                }
            }

            if (state.face == DialFace.TODAY) {
                val knob = g.point(hand.toFloat(), DialGeometry.HAND)
                drawLine(
                    colors.accent,
                    g.point(hand.toFloat(), DialGeometry.HAND - 30f),
                    g.point(hand.toFloat(), outer + 14f),
                    strokeWidth = 3.dp.toPx(),
                    cap = StrokeCap.Round,
                )
                drawCircle(colors.accent, radius = 9.dp.toPx(), center = knob)
                drawCircle(colors.background, radius = 4.dp.toPx(), center = knob)
            }
        }
        center()
    }
}

private fun DrawScope.arc(g: DialGeometry, inner: Float, outer: Float, start: Float, length: Float, color: Color) {
    if (length <= 0f) return
    val radius = (inner + outer) / 2 * g.scale
    drawArc(
        color = color,
        startAngle = DialRules.angle(start.toDouble()).toFloat() - 90f,
        sweepAngle = length / DialRules.DAY * 360f,
        useCenter = false,
        topLeft = Offset(g.centre.x - radius, g.centre.y - radius),
        size = Size(radius * 2, radius * 2),
        style = Stroke(width = (outer - inner) * g.scale),
    )
}

// The blocks as a release would leave them.
private fun preview(state: DialUiState, drag: DialDrag?): List<DialBlock> {
    if (drag == null || drag.kind == DialDragKind.NEW || !drag.moved) return state.blocks
    val moved = state.blocks.map { if (it.id == drag.id) it.copy(start = drag.start, length = drag.length) else it }
    if (!state.settings.makeRoom) return moved
    val aside = DialRules.makeRoom(
        moved.map { it.rules(it.task.state == TaskState.DONE) },
        drag.id,
        state.wake,
        state.startHour * 60 + DialRules.DAY,
    )
    return moved.map { block -> aside[block.id]?.let { block.copy(start = it) } ?: block }
}

private suspend fun PointerInputScope.ringGestures(
    state: () -> DialUiState,
    lanes: () -> Map<String, DialRules.Lane>,
    root: (Offset) -> Offset,
    onLift: () -> Unit,
    onPick: (String?) -> Unit,
    onTapEmpty: (Int) -> Unit,
    onPreview: (Int?) -> Unit,
    onDrag: (DialDrag, Offset) -> Unit,
    onDragEnd: (DialDrag) -> Unit,
) = awaitEachGesture {
    val down = awaitFirstDown(requireUnconsumed = false)
    val g = DialGeometry(size)
    val current = state()
    val touch = 22.dp.toPx()

    // An end of the picked arc changes its length, at once.
    val picked = current.pickedBlock?.takeIf { it.task.state == TaskState.OPEN }
    val edge = picked?.let { block ->
        val (from, to) = g.lane(lanes()[block.id] ?: DialRules.Lane(0, 1))
        val middle = (from + to) / 2
        listOf(DialDragKind.START to block.start, DialDragKind.END to block.end)
            .map { (kind, at) -> kind to (g.point(at.toFloat(), middle) - down.position).getDistance() }
            .filter { it.second <= touch }
            .minByOrNull { it.second }
            ?.first
    }
    val onHand = edge == null && current.face == DialFace.TODAY &&
        (g.point(current.hand.toFloat(), DialGeometry.HAND) - down.position).getDistance() <= touch

    if (onHand) {
        down.consume()
        follow(down) { change ->
            onPreview(DialRules.snap(g.minute(change.position, current.startHour).toDouble(), current.settings.snap))
        }
        onPreview(null)
        return@awaitEachGesture
    }

    if (edge != null && picked != null) {
        down.consume()
        var drag = DialDrag(picked.id, edge, picked.start, picked.length, (if (edge == DialDragKind.START) picked.start else picked.end).toFloat())
        var last = g.minute(down.position, current.startHour)
        var travelled = 0f
        val lifted = follow(down) { change ->
            travelled += change.positionChange().getDistance()
            val minute = g.minute(change.position, current.startHour)
            val raw = drag.raw + shortest(last, minute)
            last = minute
            val dayStart = current.startHour * 60
            val at = DialRules.snap(raw.toDouble(), current.settings.snap)
            val least = maxOf(DialRules.MIN_LENGTH, current.settings.snap)
            val moved = drag.moved || travelled > viewConfiguration.touchSlop
            drag = if (edge == DialDragKind.START) {
                val start = at.coerceIn(dayStart, maxOf(dayStart, picked.end - least))
                drag.copy(raw = raw, start = start, length = picked.end - start, moved = moved)
            } else {
                val end = at.coerceIn(picked.start + least, maxOf(picked.start + least, dayStart + DialRules.DAY))
                drag.copy(raw = raw, length = end - picked.start, moved = moved)
            }
            onDrag(drag, root(change.position))
        }
        onDragEnd(if (lifted) drag else drag.copy(moved = false))
        return@awaitEachGesture
    }

    val hit = hit(current, lanes(), g, down.position)
    // A tap picks; a hold lifts; moving first leaves the gesture to the list's scrolling.
    var released: PointerInputChange? = null
    var left = false
    val held = withTimeoutOrNull(viewConfiguration.longPressTimeoutMillis) {
        while (released == null && !left) {
            val change = awaitPointerEvent().changes.firstOrNull { it.id == down.id }
            if (change == null || change.isConsumed) {
                left = true
            } else if (!change.pressed) {
                released = change
            } else if ((change.position - down.position).getDistance() > viewConfiguration.touchSlop) {
                left = true
            }
        }
    } == null

    if (left) return@awaitEachGesture
    released?.let { up ->
        up.consume()
        val radius = g.radius(up.position)
        when {
            hit != null -> onPick(hit.id)
            radius >= DialRules.INNER - 30 && radius <= DialRules.OUTER + 30 ->
                onTapEmpty(DialRules.snap(g.minute(up.position, current.startHour).toDouble(), current.settings.snap))
            else -> onPick(null)
        }
        return@awaitEachGesture
    }
    if (!held || hit == null || hit.task.state != TaskState.OPEN) return@awaitEachGesture

    onLift()
    var drag = DialDrag(hit.id, DialDragKind.MOVE, hit.start, hit.length, hit.start.toFloat())
    var last = g.minute(down.position, current.startHour)
    var travelled = 0f
    onDrag(drag, root(down.position))
    val lifted = follow(down) { change ->
        travelled += change.positionChange().getDistance()
        val minute = g.minute(change.position, current.startHour)
        val raw = drag.raw + shortest(last, minute)
        last = minute
        val moved = drag.moved || travelled > viewConfiguration.touchSlop
        val start = if (moved) {
            DialRules.fit(DialRules.snap(raw.toDouble(), current.settings.snap), drag.length, current.startHour)
        } else {
            drag.start
        }
        drag = drag.copy(raw = raw, start = start, moved = moved)
        onDrag(drag, root(change.position))
    }
    // A cancelled touch (a call, a system swipe) saves nothing.
    onDragEnd(if (lifted) drag else drag.copy(moved = false))
}

// Every move of the finger until it lifts, kept from the list underneath. False when the touch was
// cancelled, which arrives as a lift that is already consumed.
private suspend fun AwaitPointerEventScope.follow(down: PointerInputChange, onMove: (PointerInputChange) -> Unit): Boolean {
    while (true) {
        val change = awaitPointerEvent().changes.firstOrNull { it.id == down.id } ?: return false
        if (!change.pressed) {
            val lifted = !change.isConsumed
            change.consume()
            return lifted
        }
        onMove(change)
        change.consume()
    }
}

/** The minutes from [from] to [to] the short way round the ring. */
internal fun shortest(from: Int, to: Int): Int = Math.floorMod(to - from + DialRules.DAY / 2, DialRules.DAY) - DialRules.DAY / 2

private fun hit(state: DialUiState, lanes: Map<String, DialRules.Lane>, g: DialGeometry, point: Offset): DialBlock? {
    val radius = g.radius(point)
    if (radius < DialRules.INNER - 24 || radius > DialRules.OUTER + 30) return null
    val minute = g.minute(point, state.startHour)
    // A short block still takes a finger's width of the ring.
    val near = state.blocks.filter {
        val pad = maxOf(0, (40 - it.length) / 2)
        minute >= it.start - pad && minute <= it.end + pad
    }
    return near.minByOrNull { block ->
        val (from, to) = g.lane(lanes[block.id] ?: DialRules.Lane(0, 1))
        abs(radius - (from + to) / 2) + abs(minute - (block.start + block.end) / 2) / 100f
    }
}
