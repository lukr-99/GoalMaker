package com.goalmaker.app.ui.quotes

import com.goalmaker.app.application.planning.QuoteItem

/** The Quotes place (docs/quotes.md): the owner's quotes in their order. */
data class QuotesUiState(
    val loaded: Boolean = false,
    val quotes: List<QuoteItem> = emptyList(),
)
