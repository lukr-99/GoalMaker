package com.goalmaker.app.ui.quotes

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.MoreVert
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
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
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.ProjectRules
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.ui.theme.AppTheme

/**
 * One quote (docs/quotes.md): its words in large type and the author under them. A tap edits it; the
 * menu edits, moves it up or down, or deletes it.
 */
@Composable
fun QuoteCard(
    quote: QuoteItem,
    canMoveUp: Boolean,
    canMoveDown: Boolean,
    onEdit: () -> Unit,
    onMove: (Int) -> Unit,
    onDelete: () -> Unit,
    modifier: Modifier = Modifier,
) {
    val colors = AppTheme.colors
    Surface(shape = AppTheme.shapes.card, color = colors.surface, modifier = modifier.fillMaxWidth()) {
        Row(verticalAlignment = Alignment.Top, modifier = Modifier.clickable(onClick = onEdit).padding(start = AppTheme.density.cardPadding.dp, top = 12.dp)) {
            Column(Modifier.weight(1f).padding(top = 4.dp, bottom = AppTheme.density.cardPadding.dp)) {
                Text(
                    quote.text,
                    style = MaterialTheme.typography.headlineSmall,
                    color = colors.text,
                )
                val maker = if (quote.madeBy == ProjectRules.CLAUDE) stringResource(R.string.quotes_by_claude) else null
                listOfNotNull(quote.author, maker).takeIf { it.isNotEmpty() }?.let { parts ->
                    Text(
                        parts.joinToString(" · "),
                        style = MaterialTheme.typography.titleSmall,
                        color = colors.textMuted,
                        modifier = Modifier.padding(top = 10.dp),
                    )
                }
            }
            Menu(quote, canMoveUp, canMoveDown, onEdit, onMove, onDelete)
        }
    }
}

@Composable
private fun Menu(
    quote: QuoteItem,
    canMoveUp: Boolean,
    canMoveDown: Boolean,
    onEdit: () -> Unit,
    onMove: (Int) -> Unit,
    onDelete: () -> Unit,
) {
    var open by remember { mutableStateOf(false) }
    Box {
        IconButton(onClick = { open = true }) {
            Icon(Icons.Outlined.MoreVert, contentDescription = stringResource(R.string.quotes_menu, quote.text.lineSequence().first()))
        }
        DropdownMenu(expanded = open, onDismissRequest = { open = false }) {
            @Composable
            fun Choice(label: String, danger: Boolean = false, action: () -> Unit) = DropdownMenuItem(
                text = { Text(label, color = if (danger) AppTheme.colors.danger else MaterialTheme.colorScheme.onSurface) },
                onClick = {
                    open = false
                    action()
                },
            )
            Choice(stringResource(R.string.quotes_edit), action = onEdit)
            if (canMoveUp) Choice(stringResource(R.string.quotes_move_up)) { onMove(-1) }
            if (canMoveDown) Choice(stringResource(R.string.quotes_move_down)) { onMove(1) }
            Choice(stringResource(R.string.quotes_delete), danger = true, action = onDelete)
        }
    }
}
