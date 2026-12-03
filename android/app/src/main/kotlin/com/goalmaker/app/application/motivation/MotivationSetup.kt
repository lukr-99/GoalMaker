package com.goalmaker.app.application.motivation

/**
 * One Motivation widget in Quote mode, as this phone keeps it (docs/quotes.md): the widget's id, its
 * copy of the words, and the quote it points at, which is null for a setup made before quotes.
 */
data class MotivationSetup(
    val widgetId: Int,
    val text: String,
    val quoteId: String?,
)
