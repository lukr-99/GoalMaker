package com.goalmaker.app.ui.dial

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.onClick
import androidx.compose.ui.semantics.role
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.ui.theme.AppTheme
import kotlinx.coroutines.launch

/**
 * The card's Done button (docs/day-dial.md, Gestures): it fills while held and completes only when
 * let go after that without having moved. A screen reader's press completes at once.
 */
@Composable
fun HoldButton(label: String, spoken: String, onDone: () -> Unit, modifier: Modifier = Modifier) {
    val colors = AppTheme.colors
    val fill = remember { Animatable(0f) }
    val scope = rememberCoroutineScope()
    val haptics = LocalHapticFeedback.current
    val done by rememberUpdatedState(onDone)
    Box(
        modifier
            .fillMaxWidth()
            .height(56.dp)
            .clip(MaterialTheme.shapes.extraLarge)
            .background(colors.primary)
            .drawBehind { drawRect(colors.onPrimary.copy(alpha = 0.3f), size = Size(size.width * fill.value, size.height)) }
            .semantics(mergeDescendants = true) {
                role = Role.Button
                contentDescription = spoken
                onClick {
                    done()
                    true
                }
            }
            .pointerInput(Unit) {
                awaitEachGesture {
                    val down = awaitFirstDown()
                    down.consume()
                    val filling = scope.launch { fill.animateTo(1f, tween(DialRules.HOLD_MS.toInt(), easing = LinearEasing)) }
                    var moved = false
                    while (true) {
                        val change = awaitPointerEvent().changes.firstOrNull { it.id == down.id } ?: break
                        if ((change.position - down.position).getDistance() > viewConfiguration.touchSlop * 2) moved = true
                        val cancelled = change.isConsumed
                        change.consume()
                        if (!change.pressed) {
                            if (cancelled) break
                            val release = DialRules.release(moved, completable = true, heldMs = change.uptimeMillis - down.uptimeMillis)
                            if (release == DialRules.Release.COMPLETE) {
                                haptics.performHapticFeedback(HapticFeedbackType.Confirm)
                                done()
                            }
                            break
                        }
                    }
                    filling.cancel()
                    scope.launch { fill.snapTo(0f) }
                }
            },
        contentAlignment = Alignment.Center,
    ) {
        Text(label, color = colors.onPrimary, style = MaterialTheme.typography.titleMedium)
    }
}
