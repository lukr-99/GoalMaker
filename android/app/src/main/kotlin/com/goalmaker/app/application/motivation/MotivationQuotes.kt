package com.goalmaker.app.application.motivation

import com.goalmaker.app.application.planning.QuoteDraft
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteList
import com.goalmaker.app.application.planning.QuoteRules

/**
 * The Motivation widgets' words as quotes (docs/quotes.md, "Keeping the words the widgets already
 * had"). Before quotes, a widget kept its words only in its own setup; [copyOld] makes each of those
 * a quote the widget points at, and [keep] does the same for words typed in the configure screen.
 * The methods block on disk, so callers run them off the main thread.
 */
class MotivationQuotes(
    private val quotes: QuoteList,
    private val setups: MotivationSetups,
    private val signedIn: () -> Boolean,
) {
    /**
     * For each widget in Quote mode with words and no quote: points it at a live quote with the
     * [same][QuoteRules.same] words, or at a new one made by the owner. Never removes a widget's words.
     * Does nothing while signed out, and nothing once every widget has a quote, so it can run at every
     * start. Returns the widgets it pointed, so the caller can draw them again.
     */
    fun copyOld(): List<Int> {
        if (!signedIn()) return emptyList()
        val waiting = waiting()
        if (waiting.isEmpty()) return emptyList()
        val live = quotes.all().toMutableList()
        val pointed = mutableListOf<Int>()
        for (setup in waiting) {
            val quote = live.firstOrNull { QuoteRules.same(it.text, setup.text) }
                ?: quotes.add(QuoteDraft(setup.text))?.also(live::add)
                ?: continue
            setups.pointAt(setup.widgetId, quote.id)
            pointed += setup.widgetId
        }
        return pointed
    }

    /** True when [copyOld] has words to copy: signed in, with a widget whose words have no quote yet. */
    fun needed(): Boolean = signedIn() && waiting().isNotEmpty()

    /**
     * The quote for words typed in the widget's configure screen: a live quote with the same words, or
     * a new one made by the owner. Null with blank words or while signed out, when the widget keeps
     * only its copy until [copyOld] runs after the next sign-in.
     */
    fun keep(text: String): QuoteItem? {
        if (!signedIn() || text.isBlank()) return null
        return quotes.all().firstOrNull { QuoteRules.same(it.text, text) } ?: quotes.add(QuoteDraft(text))
    }

    private fun waiting(): List<MotivationSetup> = setups.quoteSetups().filter { it.quoteId == null && it.text.isNotBlank() }
}
