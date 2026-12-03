package com.goalmaker.app.application.planning

/**
 * A quote as the Quotes place shows it (docs/quotes.md): a line of words the owner keeps to motivate
 * themselves, with who said it or where it is from ([author]) if they like.
 */
data class QuoteItem(
    val id: String,
    val text: String,
    val author: String? = null,
    val position: Double = 0.0,
    val createdAt: String = "",
    val madeBy: String = ProjectRules.OWNER,
    val deleted: Boolean = false,
)
