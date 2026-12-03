package com.goalmaker.app.ui.widget

import android.content.Context
import android.content.SharedPreferences
import com.goalmaker.app.application.motivation.MotivationSetup
import com.goalmaker.app.application.motivation.MotivationSetups
import com.goalmaker.app.application.planning.GoalHorizon
import com.goalmaker.app.application.planning.QuoteRules

/**
 * Where each Motivation widget's setup is kept: on this device only, one entry per widget the
 * launcher placed, keyed by its app widget id. It never syncs, because a widget belongs to the
 * home screen it sits on; the words it shows are a synced quote (docs/quotes.md), and the setup keeps
 * the quote's id and a copy of its words. A widget with no entry yet shows this week's goals.
 * Setups written before quotes have no quote id and read back with none.
 */
class MotivationStore(private val prefs: SharedPreferences) : MotivationSetups {
    fun read(widgetId: Int): MotivationChoice {
        val fallback = MotivationChoice()
        return MotivationChoice(
            mode = MotivationMode.of(prefs.getString(key(widgetId, MODE), null)) ?: fallback.mode,
            text = prefs.getString(key(widgetId, TEXT), null) ?: fallback.text,
            horizon = GoalHorizon.of(prefs.getString(key(widgetId, HORIZON), null))
                ?.takeIf { it in MotivationChoice.HORIZONS } ?: fallback.horizon,
            quoteId = prefs.getString(key(widgetId, QUOTE), null)?.takeIf(String::isNotBlank),
        )
    }

    fun write(widgetId: Int, choice: MotivationChoice) {
        val edit = prefs.edit()
            .putString(key(widgetId, MODE), choice.mode.id)
            .putString(key(widgetId, TEXT), QuoteRules.cut(choice.text.trim(), MotivationChoice.MAX_TEXT))
            .putString(key(widgetId, HORIZON), choice.horizon.id)
        if (choice.quoteId != null) edit.putString(key(widgetId, QUOTE), choice.quoteId) else edit.remove(key(widgetId, QUOTE))
        edit.apply()
    }

    /**
     * The widget was taken off the home screen, so its setup goes too: its words are a quote by now.
     * Words that are not a quote yet (the phone was signed out since) stay until the copy to quotes
     * runs, so removing a widget never loses them (docs/quotes.md).
     */
    fun forget(widgetId: Int) {
        val choice = read(widgetId)
        if (choice.mode == MotivationMode.TEXT && choice.quoteId == null && choice.text.isNotBlank()) return
        prefs.edit()
            .remove(key(widgetId, MODE))
            .remove(key(widgetId, TEXT))
            .remove(key(widgetId, HORIZON))
            .remove(key(widgetId, QUOTE))
            .apply()
    }

    override fun quoteSetups(): List<MotivationSetup> = prefs.all.keys
        .mapNotNull { name -> name.removeSuffix(".$MODE").takeIf { it != name }?.toIntOrNull() }
        .sorted()
        .map { widgetId -> widgetId to read(widgetId) }
        .filter { (_, choice) -> choice.mode == MotivationMode.TEXT }
        .map { (widgetId, choice) -> MotivationSetup(widgetId, choice.text, choice.quoteId) }

    // Committed at once: the copy runs at start-up, and the process may go before an apply lands.
    override fun pointAt(widgetId: Int, quoteId: String) {
        prefs.edit().putString(key(widgetId, QUOTE), quoteId).commit()
    }

    private fun key(widgetId: Int, field: String) = "$widgetId.$field"

    companion object {
        private const val FILE = "motivation_widgets"
        private const val MODE = "mode"
        private const val TEXT = "text"
        private const val HORIZON = "horizon"
        private const val QUOTE = "quote"

        fun of(context: Context): MotivationStore =
            MotivationStore(context.applicationContext.getSharedPreferences(FILE, Context.MODE_PRIVATE))
    }
}
