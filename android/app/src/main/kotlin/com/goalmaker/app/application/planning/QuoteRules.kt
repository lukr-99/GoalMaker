package com.goalmaker.app.application.planning

import java.time.Instant

/**
 * Quotes (docs/quotes.md), pinned by contracts/vectors/quotes.json, which the Windows app and the
 * connector run too: what is kept of the words and the author, the order of the place, and whether
 * two sets of words are the same quote.
 */
object QuoteRules {
    /** The longest words kept, the Motivation widget's old limit. */
    const val MAX_TEXT = 400

    /** The longest author kept. */
    const val MAX_AUTHOR = 200

    /**
     * The words and the author as they are written: both trimmed at the ends, longer ones cut to their
     * limit, and a blank author is none. Null when the words are blank.
     */
    fun clean(text: String?, author: String?): QuoteDraft? {
        val words = cut(text.orEmpty().trim(), MAX_TEXT)
        if (words.isEmpty()) return null
        val by = author?.trim()?.let { cut(it, MAX_AUTHOR) }?.takeIf(String::isNotEmpty)
        return QuoteDraft(words, by)
    }

    /**
     * The first [limit] characters of [text], one fewer when the last would be the first half of a
     * two-part character (an emoji, say), so it is never cut in half. The Windows app and the
     * connector cut the same way.
     */
    fun cut(text: String, limit: Int): String {
        if (text.length <= limit) return text
        val end = if (limit > 0 && text[limit - 1].isHighSurrogate()) limit - 1 else limit
        return text.substring(0, end)
    }

    /** By position, then when they were made, then id. */
    fun ordered(quotes: List<QuoteItem>): List<QuoteItem> = quotes.sortedWith(
        compareBy<QuoteItem> { it.position }.thenBy { instant(it.createdAt) }.thenBy { it.id },
    )

    /**
     * True when [a] and [b] are the same words once cleaned, letter case and the author aside, with
     * every run of spaces and line breaks inside counted as one space.
     */
    fun same(a: String, b: String): Boolean = key(a) == key(b)

    private fun key(text: String): String =
        cut(text.trim(), MAX_TEXT).split(SPACES).filter(String::isNotEmpty).joinToString(" ").lowercase()

    private fun instant(text: String): Instant = if (text.isEmpty()) Instant.EPOCH else Instant.parse(text)

    private val SPACES = Regex("\\s+")
}
