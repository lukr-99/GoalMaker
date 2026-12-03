package com.goalmaker.app.ui.widget

import androidx.compose.foundation.border
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.consumeWindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.selection.selectableGroup
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Close
import androidx.compose.material3.Button
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.RadioButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.GoalHorizon
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteRules
import com.goalmaker.app.ui.components.ChoiceChip
import com.goalmaker.app.ui.components.ScreenTitle
import com.goalmaker.app.ui.theme.AppTheme

/**
 * Sets up one Motivation widget (docs/quotes.md): a quote, or the goals of this week, month or year.
 * Quote lists the saved [quotes] to pick one, and has a New quote field; [onSave] gets the picked
 * quote's id with a copy of its words, or the typed words with no quote id, which the caller adds to
 * the Quotes list. [quotes] is null while it loads. The goals are read from the replica each time the
 * widget is drawn.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun MotivationConfigureScreen(
    initial: MotivationChoice,
    quotes: List<QuoteItem>?,
    onSave: (MotivationChoice) -> Unit,
    onCancel: () -> Unit,
) {
    var mode by rememberSaveable { mutableStateOf(initial.mode) }
    var picked by rememberSaveable { mutableStateOf(initial.quoteId) }
    var typed by rememberSaveable { mutableStateOf(if (initial.quoteId == null) initial.text else "") }
    var horizon by rememberSaveable { mutableStateOf(initial.horizon) }

    // A picked quote that was deleted since: its words come back as a new one to save.
    LaunchedEffect(quotes) {
        if (quotes != null && picked != null && quotes.none { it.id == picked }) {
            if (typed.isBlank()) typed = initial.text
            picked = null
        }
    }

    val pickedQuote = quotes?.firstOrNull { it.id == picked }
    val choice = when {
        mode == MotivationMode.GOALS -> initial.copy(mode = mode, horizon = horizon)
        pickedQuote != null -> initial.copy(mode = mode, horizon = horizon, quoteId = pickedQuote.id, text = pickedQuote.text)
        else -> initial.copy(mode = mode, horizon = horizon, quoteId = null, text = typed)
    }
    Scaffold(
        topBar = {
            TopAppBar(
                title = { ScreenTitle(stringResource(R.string.widget_motivation_setup_title)) },
                navigationIcon = {
                    IconButton(onClick = onCancel) {
                        Icon(Icons.Outlined.Close, contentDescription = stringResource(R.string.widget_motivation_setup_cancel))
                    }
                },
            )
        },
    ) { padding ->
        Column(
            verticalArrangement = Arrangement.spacedBy(12.dp),
            modifier = Modifier
                .fillMaxSize()
                .padding(padding)
                .consumeWindowInsets(padding)
                .imePadding()
                .navigationBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp, vertical = 8.dp),
        ) {
            Label(stringResource(R.string.widget_motivation_setup_show))
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                ChoiceChip(mode == MotivationMode.TEXT, { mode = MotivationMode.TEXT }, stringResource(R.string.widget_motivation_mode_text))
                ChoiceChip(mode == MotivationMode.GOALS, { mode = MotivationMode.GOALS }, stringResource(R.string.widget_motivation_mode_goals))
            }
            if (mode == MotivationMode.TEXT) {
                Label(stringResource(R.string.widget_motivation_setup_quotes))
                when {
                    quotes == null -> Unit
                    quotes.isEmpty() -> Text(
                        stringResource(R.string.widget_motivation_no_quotes),
                        style = MaterialTheme.typography.bodyMedium,
                        color = AppTheme.colors.textMuted,
                    )
                    else -> Column(verticalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.selectableGroup()) {
                        quotes.forEach { quote ->
                            QuoteChoice(quote, selected = quote.id == picked) { picked = quote.id }
                        }
                    }
                }
                OutlinedTextField(
                    value = typed,
                    onValueChange = {
                        typed = QuoteRules.cut(it, MotivationChoice.MAX_TEXT)
                        if (it.isNotBlank()) picked = null
                    },
                    label = { Text(stringResource(R.string.widget_motivation_text_label)) },
                    placeholder = { Text(stringResource(R.string.widget_motivation_text_placeholder)) },
                    supportingText = { Text(stringResource(R.string.widget_motivation_text_hint)) },
                    minLines = 2,
                    maxLines = 8,
                    keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
                    modifier = Modifier.fillMaxWidth(),
                )
            } else {
                Label(stringResource(R.string.widget_motivation_setup_which))
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    MotivationChoice.HORIZONS.forEach { option ->
                        ChoiceChip(horizon == option, { horizon = option }, stringResource(labelOf(option)))
                    }
                }
                Text(
                    stringResource(R.string.widget_motivation_goals_hint),
                    style = MaterialTheme.typography.bodySmall,
                    color = AppTheme.colors.textMuted,
                )
            }
            Button(onClick = { onSave(choice) }, enabled = choice.ready, modifier = Modifier.fillMaxWidth()) {
                Text(stringResource(R.string.widget_motivation_setup_save))
            }
        }
    }
}

/** One saved quote to pick, read out as a radio button with its words and author. */
@Composable
private fun QuoteChoice(quote: QuoteItem, selected: Boolean, onPick: () -> Unit) {
    val colors = AppTheme.colors
    Surface(
        shape = AppTheme.shapes.row,
        color = if (selected) colors.accent.copy(alpha = if (colors.isDark) 0.28f else 0.20f) else colors.surface,
        modifier = Modifier
            .fillMaxWidth()
            .border(1.dp, if (selected) colors.accent else colors.outline, AppTheme.shapes.row)
            .selectable(selected = selected, onClick = onPick, role = Role.RadioButton),
    ) {
        Row(verticalAlignment = Alignment.CenterVertically, modifier = Modifier.heightIn(min = 56.dp).padding(end = 12.dp)) {
            // The row is the radio button, so this one is only drawn.
            RadioButton(selected = selected, onClick = null, modifier = Modifier.padding(12.dp))
            Column(Modifier.weight(1f).padding(vertical = 8.dp)) {
                Text(
                    quote.text,
                    style = MaterialTheme.typography.bodyLarge,
                    fontWeight = FontWeight.Medium,
                    color = colors.text,
                    maxLines = 4,
                    overflow = TextOverflow.Ellipsis,
                )
                quote.author?.let {
                    Text(it, style = MaterialTheme.typography.bodySmall, color = colors.textMuted, maxLines = 1, overflow = TextOverflow.Ellipsis)
                }
            }
        }
    }
}

@Composable
private fun Label(text: String) {
    Text(
        text,
        style = MaterialTheme.typography.labelLarge,
        color = AppTheme.colors.accent,
        modifier = Modifier.semantics { heading() },
    )
}

private fun labelOf(horizon: GoalHorizon): Int = when (horizon) {
    GoalHorizon.YEAR -> R.string.widget_motivation_pick_year
    GoalHorizon.MONTH -> R.string.widget_motivation_pick_month
    else -> R.string.widget_motivation_pick_week
}
