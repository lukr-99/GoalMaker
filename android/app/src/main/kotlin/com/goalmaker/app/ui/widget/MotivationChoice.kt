package com.goalmaker.app.ui.widget

import com.goalmaker.app.application.planning.GoalHorizon
import com.goalmaker.app.application.planning.QuoteRules

/**
 * How one Motivation widget is set up in its configure screen (docs/quotes.md): a quote, or the goals
 * of one [horizon]. In Quote mode [quoteId] is the picked quote and [text] a copy of its words, which
 * the widget draws when the quote is gone; a setup made before quotes has words and no quote id. Both
 * modes' fields are kept, so switching back and forth loses nothing.
 */
data class MotivationChoice(
    val mode: MotivationMode = MotivationMode.GOALS,
    val text: String = "",
    val horizon: GoalHorizon = GoalHorizon.WEEK,
    val quoteId: String? = null,
) {
    /** True when there is something to show: a quote or words, or goals picked. */
    val ready: Boolean get() = mode == MotivationMode.GOALS || quoteId != null || text.isNotBlank()

    companion object {
        /** The horizons a Motivation widget can show; a day's goals change too fast to motivate. */
        val HORIZONS = listOf(GoalHorizon.WEEK, GoalHorizon.MONTH, GoalHorizon.YEAR)

        /** The longest copy of the words kept, the same as a quote's. */
        const val MAX_TEXT = QuoteRules.MAX_TEXT
    }
}
