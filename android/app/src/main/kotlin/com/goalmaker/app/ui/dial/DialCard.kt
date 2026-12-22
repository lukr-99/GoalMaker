package com.goalmaker.app.ui.dial

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Close
import androidx.compose.material.icons.outlined.MoreVert
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.FilledTonalButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.TaskState
import com.goalmaker.app.domain.planning.DialRules
import com.goalmaker.app.ui.composer.lengthLabel
import com.goalmaker.app.ui.theme.AppTheme

/** The lengths the card offers. */
private val LENGTHS = listOf(15, 30, 45, 60, 90, 120, 180, 240)

/**
 * The picked task with big buttons (docs/day-dial.md): Done held, earlier, later, length, the other
 * day, no time, and the rest behind More.
 */
@Composable
fun DialCard(
    state: DialUiState,
    onDone: (String) -> Unit,
    onMove: (String, Int) -> Unit,
    onLength: (String, Int) -> Unit,
    onSendAway: (String) -> Unit,
    onUntime: (String) -> Unit,
    onTopPriority: (String, Boolean) -> Unit,
    onDrop: (String) -> Unit,
    onOpen: (String) -> Unit,
    onClose: () -> Unit,
    modifier: Modifier = Modifier,
) {
    val task = state.picked ?: return
    val block = state.pickedBlock
    val open = task.state == TaskState.OPEN
    var more by remember { mutableStateOf(false) }
    var lengths by remember { mutableStateOf(false) }
    Surface(
        color = AppTheme.colors.surface,
        contentColor = AppTheme.colors.text,
        shape = MaterialTheme.shapes.extraLarge,
        shadowElevation = 8.dp,
        modifier = modifier.padding(8.dp).fillMaxWidth(),
    ) {
        Column(Modifier.padding(start = 16.dp, end = 12.dp, top = 4.dp, bottom = 12.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Column(Modifier.weight(1f).padding(top = 8.dp)) {
                    Text(task.title, style = MaterialTheme.typography.titleMedium, maxLines = 2, overflow = TextOverflow.Ellipsis)
                    Text(
                        when {
                            !open -> stringResource(R.string.dial_done)
                            block != null -> DialLabels.span(block.start, block.length)
                            else -> stringResource(R.string.dial_tap_ring, lengthLabel(DialRules.length(task.durationMinutes)))
                        },
                        style = MaterialTheme.typography.bodyMedium,
                        color = AppTheme.colors.textMuted,
                    )
                }
                Box {
                    IconButton(onClick = { more = true }) { Icon(Icons.Outlined.MoreVert, contentDescription = stringResource(R.string.dial_more)) }
                    DropdownMenu(expanded = more, onDismissRequest = { more = false }) {
                        fun close(then: () -> Unit) {
                            more = false
                            then()
                        }
                        DropdownMenuItem(text = { Text(stringResource(R.string.dial_open)) }, onClick = { close { onOpen(task.id) } })
                        if (open) {
                            DropdownMenuItem(
                                text = { Text(stringResource(if (task.topPriority) R.string.dial_not_top else R.string.dial_top)) },
                                onClick = { close { onTopPriority(task.id, !task.topPriority) } },
                            )
                            DropdownMenuItem(text = { Text(stringResource(R.string.dial_drop)) }, onClick = { close { onDrop(task.id) } })
                        }
                    }
                }
                IconButton(onClick = onClose) { Icon(Icons.Outlined.Close, contentDescription = stringResource(R.string.dial_close_card)) }
            }
            if (!open) return@Column
            HoldButton(stringResource(R.string.dial_hold_done), stringResource(R.string.dial_done_action), onDone = { onDone(task.id) })
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                if (block != null) Choice(stringResource(R.string.dial_earlier)) { onMove(task.id, block.start - state.settings.snap) }
                if (block != null) Choice(stringResource(R.string.dial_later)) { onMove(task.id, block.start + state.settings.snap) }
                Box(Modifier.weight(1f)) {
                    FilledTonalButton(
                        onClick = { lengths = true },
                        contentPadding = PaddingValues(horizontal = 4.dp),
                        modifier = Modifier.fillMaxWidth().heightIn(min = 48.dp),
                    ) { Text(lengthLabel(DialRules.length(task.durationMinutes)), maxLines = 1) }
                    DropdownMenu(expanded = lengths, onDismissRequest = { lengths = false }) {
                        LENGTHS.forEach { minutes ->
                            DropdownMenuItem(
                                text = { Text(lengthLabel(minutes)) },
                                onClick = {
                                    lengths = false
                                    onLength(task.id, minutes)
                                },
                            )
                        }
                    }
                }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Choice(stringResource(if (state.face == DialFace.TODAY) R.string.lists_tomorrow else R.string.lists_today)) { onSendAway(task.id) }
                if (block != null) Choice(stringResource(R.string.dial_no_time)) { onUntime(task.id) }
            }
        }
    }
}

@Composable
private fun RowScope.Choice(label: String, onClick: () -> Unit) {
    FilledTonalButton(onClick = onClick, contentPadding = PaddingValues(horizontal = 4.dp), modifier = Modifier.weight(1f).heightIn(min = 48.dp)) {
        Text(label, maxLines = 1, overflow = TextOverflow.Ellipsis)
    }
}
