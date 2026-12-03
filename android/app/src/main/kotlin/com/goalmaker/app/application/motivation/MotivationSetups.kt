package com.goalmaker.app.application.motivation

/**
 * Where this phone keeps its Motivation widgets' setups (docs/quotes.md). The setups belong to the
 * home screen, so they stay on the device; the widget code keeps them.
 */
interface MotivationSetups {
    /** Every widget setup in Quote mode, with or without words. */
    fun quoteSetups(): List<MotivationSetup>

    /** Points widget [widgetId] at quote [quoteId], keeping its copy of the words. */
    fun pointAt(widgetId: Int, quoteId: String)
}
