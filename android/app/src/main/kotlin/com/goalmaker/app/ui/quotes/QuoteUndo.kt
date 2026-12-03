package com.goalmaker.app.ui.quotes

/** A quote just deleted, which the place offers to bring back for a moment. */
data class QuoteUndo(val text: String, val undo: () -> Unit)
