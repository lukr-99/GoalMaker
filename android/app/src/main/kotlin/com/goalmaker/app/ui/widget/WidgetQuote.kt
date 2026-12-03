package com.goalmaker.app.ui.widget

/** The words a Motivation widget in Quote mode draws, and the author under them when there is one. */
data class WidgetQuote(
    val text: String,
    val author: String? = null,
)
