package com.goalmaker.app.ui.settings

import androidx.compose.ui.focus.FocusRequester

/** What the list needs to draw its rows: which there are, which is open beside it, and what a tap does. */
class SettingsListRows(
    val categories: List<SettingsCategory>,
    /** The page beside the list, or null on a phone, where the list has no selection. */
    val selected: SettingsCategory?,
    val sideBySide: Boolean,
    val focus: (SettingsCategory) -> FocusRequester,
    val onOpen: (SettingsCategory) -> Unit,
)
