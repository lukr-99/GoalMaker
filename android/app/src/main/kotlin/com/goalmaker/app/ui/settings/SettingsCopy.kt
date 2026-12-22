package com.goalmaker.app.ui.settings

/** Looks up copy by its resource id, so [SettingsSummary] needs no screen. */
interface SettingsCopy {
    fun text(id: Int, vararg arguments: Any): String
    fun count(id: Int, count: Int): String
}
