package com.goalmaker.app.domain.settings

/**
 * How Settings moves between its list of categories and their pages, shared with the Windows app
 * through contracts/vectors/settings.json. Categories are whatever the app names them by, so the
 * same rules run over the phone's enum and the contract's ids.
 */
object SettingsPageRules {
    /** From this content width in dp the list and a page sit side by side. */
    const val SIDE_BY_SIDE_FROM = 720

    /** The Saved mark next to a control: in, hold, out. */
    const val SAVED_IN_MILLIS = 120
    const val SAVED_HOLD_MILLIS = 1_500L
    const val SAVED_OUT_MILLIS = 250

    /**
     * The category whose page is on screen, or null for the list. One that is not in [categories]
     * shows the list. Side by side a page is always open: the first one when none was picked.
     */
    fun <T> shownPage(open: T?, categories: List<T>, sideBySide: Boolean): T? =
        open?.takeIf { it in categories } ?: categories.firstOrNull().takeIf { sideBySide }

    /** Whether Back closes the [shown] page and returns to the list; otherwise it leaves Settings. */
    fun <T> backCloses(shown: T?, sideBySide: Boolean): Boolean = shown != null && !sideBySide

    /**
     * Whether opening Settings from the gear lands on Updates: while an update waits and nothing went
     * wrong, since the mark on the gear stands for the update then. Problems are above the list.
     */
    fun landsOnUpdates(hasProblems: Boolean, updateWaiting: Boolean): Boolean = updateWaiting && !hasProblems
}
