package com.goalmaker.app.ui.widget

/**
 * What a Motivation widget shows: a quote, or the owner's current goals. The quote mode keeps the id
 * "text" it had when it showed the owner's own words, so setups made before quotes read back.
 */
enum class MotivationMode(val id: String) {
    TEXT("text"),
    GOALS("goals"),
    ;

    companion object {
        fun of(id: String?): MotivationMode? = entries.firstOrNull { it.id == id }
    }
}
