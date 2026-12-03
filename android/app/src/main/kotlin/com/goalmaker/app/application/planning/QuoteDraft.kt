package com.goalmaker.app.application.planning

/** What the owner types for a quote (docs/quotes.md): the words, and who said them if they like. */
data class QuoteDraft(
    val text: String,
    val author: String? = null,
)
