package com.goalmaker.app.ui.settings

import androidx.annotation.StringRes
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.Label
import androidx.compose.material.icons.rounded.AccountCircle
import androidx.compose.material.icons.rounded.AutoAwesome
import androidx.compose.material.icons.rounded.Code
import androidx.compose.material.icons.rounded.DonutLarge
import androidx.compose.material.icons.rounded.EventNote
import androidx.compose.material.icons.rounded.Info
import androidx.compose.material.icons.rounded.Palette
import androidx.compose.material.icons.rounded.Save
import androidx.compose.material.icons.rounded.SystemUpdate
import androidx.compose.ui.graphics.vector.ImageVector
import com.goalmaker.app.R
import com.goalmaker.app.application.update.UpdateRequest
import com.goalmaker.app.domain.settings.SettingsPageRules

/**
 * One row in the list Settings opens on, and the page it opens, in list order: its id in
 * contracts/vectors/settings.json, its icon, its title and the line that says what the page is for.
 */
enum class SettingsCategory(val id: String, val icon: ImageVector, @StringRes val title: Int, @StringRes val description: Int) {
    ACCOUNT("account", Icons.Rounded.AccountCircle, R.string.settings_account, R.string.settings_account_description),
    APPEARANCE("appearance", Icons.Rounded.Palette, R.string.settings_appearance, R.string.settings_appearance_description),
    PLANNING("planning", Icons.Rounded.EventNote, R.string.settings_planning, R.string.settings_planning_description),
    DAY_DIAL("day-dial", Icons.Rounded.DonutLarge, R.string.settings_day_dial, R.string.settings_day_dial_description),
    AREAS("areas", Icons.AutoMirrored.Rounded.Label, R.string.areas_title, R.string.settings_areas_description),
    CLAUDE("claude", Icons.Rounded.AutoAwesome, R.string.settings_claude, R.string.settings_claude_description),
    DATA("data", Icons.Rounded.Save, R.string.settings_backup, R.string.settings_data_description),
    UPDATES("updates", Icons.Rounded.SystemUpdate, R.string.settings_updates, R.string.settings_updates_description),
    ABOUT("about", Icons.Rounded.Info, R.string.settings_about, R.string.settings_about_description),

    /** Only in a dev build. */
    DEVELOPER("developer", Icons.Rounded.Code, R.string.settings_developer, R.string.settings_developer_description),
    ;

    companion object {
        /** The categories this build shows, in list order. */
        fun visible(devBuild: Boolean): List<SettingsCategory> = entries.filter { it != DEVELOPER || devBuild }

        /** The page the update notification opens, or null when it asked for nothing. */
        fun target(request: UpdateRequest?): SettingsCategory? = request?.let { UPDATES }

        /** The page Settings opens on, or null for the list: what a notification asked for, or what the gear's mark stands for. */
        fun landing(request: UpdateRequest?, hasProblems: Boolean, updateWaiting: Boolean): SettingsCategory? =
            target(request) ?: UPDATES.takeIf { SettingsPageRules.landsOnUpdates(hasProblems, updateWaiting) }
    }
}
