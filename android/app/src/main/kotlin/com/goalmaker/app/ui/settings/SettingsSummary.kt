package com.goalmaker.app.ui.settings

import com.goalmaker.app.R
import com.goalmaker.app.domain.settings.ThemeMode
import java.time.format.DateTimeFormatter

/** The one line under a category in the Settings list: what it is set to now (docs/design/spec.md, Settings). */
object SettingsSummary {
    private val clock = DateTimeFormatter.ofPattern("HH:mm")

    fun of(category: SettingsCategory, state: SettingsUiState, areas: Int, tags: Int, copy: SettingsCopy): String = when (category) {
        // The address stays on the Account page: the list may be on a screen somebody else sees.
        SettingsCategory.ACCOUNT -> when {
            state.appInfo.localOnly && state.appLock -> copy.text(R.string.settings_summary_local_locked)
            state.appInfo.localOnly -> copy.text(R.string.settings_summary_local)
            state.appLock -> copy.text(R.string.settings_summary_signed_in_locked)
            else -> copy.text(R.string.settings_summary_signed_in)
        }
        SettingsCategory.APPEARANCE -> copy.text(
            when (state.appearance.mode) {
                ThemeMode.SYSTEM -> R.string.settings_summary_theme_system
                ThemeMode.LIGHT -> R.string.settings_summary_theme_light
                ThemeMode.DARK -> R.string.settings_summary_theme_dark
            },
            state.themes.firstOrNull { it.id == state.themeId }?.name.orEmpty(),
        )
        SettingsCategory.PLANNING -> {
            val start = "%02d:00".format(state.dayStartHour)
            state.planTomorrowReminder?.let { copy.text(R.string.settings_summary_planning_on, start, clock.format(it)) }
                ?: copy.text(R.string.settings_summary_planning_off, start)
        }
        SettingsCategory.DAY_DIAL ->
            copy.text(R.string.settings_summary_day_dial, clock.format(state.dial.wake), clock.format(state.dial.bed), state.dial.snap)
        SettingsCategory.AREAS -> copy.text(
            R.string.settings_summary_areas,
            copy.count(R.plurals.settings_summary_areas_count, areas),
            copy.count(R.plurals.settings_summary_tags_count, tags),
        )
        SettingsCategory.CLAUDE -> copy.text(R.string.settings_summary_claude)
        SettingsCategory.DATA -> copy.text(R.string.settings_summary_data)
        SettingsCategory.UPDATES -> state.waitingUpdate
            ?.let { copy.text(R.string.settings_summary_update_ready, it.manifest.version.toString()) }
            ?: copy.text(R.string.settings_summary_version, state.appInfo.versionName)
        SettingsCategory.ABOUT -> copy.text(R.string.settings_summary_about)
        SettingsCategory.DEVELOPER -> copy.text(R.string.settings_summary_developer)
    }

    /** Whether the row wears the accent mark: only Updates, while a new version waits. */
    fun needsAttention(category: SettingsCategory, state: SettingsUiState): Boolean =
        category == SettingsCategory.UPDATES && state.waitingUpdate != null
}
