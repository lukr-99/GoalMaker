package com.goalmaker.app.ui.settings

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Download
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.focus.focusRequester
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.goalmaker.app.ui.theme.AppTheme

/**
 * The rows Settings opens on: a card for each category with its icon, its title, what it is set to
 * now, and an arrow. The whole row is the button. Beside a page the open row is selected; on a phone
 * nothing is, so a row is a plain button and TalkBack says no more.
 */
@Composable
fun SettingsCategoryList(
    rows: SettingsListRows,
    summary: (SettingsCategory) -> String,
    attention: (SettingsCategory) -> Boolean,
) {
    Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
        rows.categories.forEach { category ->
            CategoryRow(
                category = category,
                summary = summary(category),
                attention = attention(category),
                selected = (category == rows.selected).takeIf { rows.sideBySide },
                focus = rows.focus(category),
                onOpen = { rows.onOpen(category) },
            )
        }
    }
}

@Composable
private fun CategoryRow(
    category: SettingsCategory,
    summary: String,
    attention: Boolean,
    selected: Boolean?,
    focus: FocusRequester,
    onOpen: () -> Unit,
) {
    val colors = AppTheme.colors
    Surface(
        color = colors.surface,
        contentColor = colors.text,
        shape = AppTheme.shapes.card,
        border = if (selected == true) BorderStroke(2.dp, colors.accent) else null,
        modifier = Modifier.fillMaxWidth(),
    ) {
        Row(
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(14.dp),
            modifier = Modifier
                .focusRequester(focus)
                .then(
                    if (selected == null) {
                        Modifier.clickable(role = Role.Button, onClick = onOpen)
                    } else {
                        Modifier.selectable(selected = selected, role = Role.Tab, onClick = onOpen)
                    },
                )
                .testTag("settings_cat_${category.id}")
                .heightIn(min = 64.dp)
                .padding(horizontal = 14.dp, vertical = 10.dp),
        ) {
            Box(
                contentAlignment = Alignment.Center,
                modifier = Modifier
                    .size(40.dp)
                    .clip(CircleShape)
                    .background(if (attention) colors.accent else colors.surfaceVariant),
            ) {
                Icon(
                    if (attention) Icons.Rounded.Download else category.icon,
                    contentDescription = null,
                    tint = if (attention) colors.onAccent else colors.text,
                    modifier = Modifier.size(22.dp),
                )
            }
            Column(Modifier.weight(1f)) {
                Text(stringResource(category.title), style = MaterialTheme.typography.titleSmall, color = colors.text)
                Text(
                    summary,
                    style = MaterialTheme.typography.bodyMedium,
                    color = colors.textMuted,
                    maxLines = 2,
                    overflow = TextOverflow.Ellipsis,
                )
            }
            Text(
                "›",
                style = MaterialTheme.typography.titleLarge,
                color = colors.textMuted,
                modifier = Modifier.clearAndSetSemantics { },
            )
        }
    }
}
