package com.goalmaker.app.ui.widget

import android.app.Application
import android.content.Context
import android.content.SharedPreferences
import com.goalmaker.app.application.motivation.MotivationSetup
import com.goalmaker.app.application.planning.GoalHorizon
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config

/** Each Motivation widget's own setup, kept on the device per widget (docs/widgets.md). */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class MotivationStoreTest {
    private lateinit var prefs: SharedPreferences
    private lateinit var store: MotivationStore

    @Before
    fun setUp() {
        val context = RuntimeEnvironment.getApplication()
        prefs = context.getSharedPreferences("motivation_test", Context.MODE_PRIVATE)
        prefs.edit().clear().commit()
        store = MotivationStore(prefs)
    }

    @Test
    fun `a setup written by 1_18 reads back in Quote mode with its words and no quote id`() {
        // 1.18 kept three keys per widget, with "text" for its own words.
        prefs.edit().putString("7.mode", "text").putString("7.text", "Keep going").putString("7.horizon", "month").commit()

        assertEquals(MotivationChoice(MotivationMode.TEXT, "Keep going", GoalHorizon.MONTH, quoteId = null), store.read(7))
        assertEquals(listOf(MotivationSetup(7, "Keep going", null)), store.quoteSetups())
    }

    @Test
    fun `the picked quote's id is kept with the copy of its words`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Keep going", quoteId = "q1"))

        assertEquals(MotivationChoice(MotivationMode.TEXT, "Keep going", quoteId = "q1"), store.read(7))

        store.write(7, MotivationChoice(MotivationMode.TEXT, "My own words", quoteId = null))
        assertNull(store.read(7).quoteId)
    }

    @Test
    fun `pointing a widget at a quote keeps everything else`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Keep going", GoalHorizon.YEAR))

        store.pointAt(7, "q1")

        assertEquals(MotivationChoice(MotivationMode.TEXT, "Keep going", GoalHorizon.YEAR, quoteId = "q1"), store.read(7))
    }

    @Test
    fun `only widgets in Quote mode are quote setups`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Keep going", quoteId = "q1"))
        store.write(8, MotivationChoice(MotivationMode.GOALS, "Old words", GoalHorizon.MONTH))
        store.write(12, MotivationChoice(MotivationMode.TEXT, ""))

        assertEquals(
            listOf(MotivationSetup(7, "Keep going", "q1"), MotivationSetup(12, "", null)),
            store.quoteSetups(),
        )
    }

    @Test
    fun `a widget with no setup shows this week's goals`() {
        assertEquals(MotivationChoice(MotivationMode.GOALS, "", GoalHorizon.WEEK), store.read(7))
    }

    @Test
    fun `the owner's text is kept per widget, lines and all`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Free time is not wasted time.\nRest counts.", GoalHorizon.WEEK))
        store.write(8, MotivationChoice(MotivationMode.GOALS, "", GoalHorizon.YEAR))

        assertEquals(MotivationChoice(MotivationMode.TEXT, "Free time is not wasted time.\nRest counts.", GoalHorizon.WEEK), store.read(7))
        assertEquals(MotivationChoice(MotivationMode.GOALS, "", GoalHorizon.YEAR), store.read(8))
    }

    @Test
    fun `the text is trimmed and kept short`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "  " + "a".repeat(MotivationChoice.MAX_TEXT + 50) + "  "))

        assertEquals(MotivationChoice.MAX_TEXT, store.read(7).text.length)
    }

    @Test
    fun `a removed widget forgets its setup`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Keep going", GoalHorizon.MONTH, quoteId = "q1"))

        store.forget(7)

        assertEquals(MotivationChoice(), store.read(7))
        assertTrue(store.quoteSetups().isEmpty())
    }

    @Test
    fun `a removed widget keeps words that are not a quote yet, for the copy to quotes`() {
        store.write(7, MotivationChoice(MotivationMode.TEXT, "Keep going", GoalHorizon.MONTH))

        store.forget(7)

        assertEquals(listOf(MotivationSetup(7, "Keep going", null)), store.quoteSetups())
    }

    @Test
    fun `a removed Goals widget forgets its setup`() {
        store.write(7, MotivationChoice(MotivationMode.GOALS, "Old words", GoalHorizon.YEAR))

        store.forget(7)

        assertEquals(MotivationChoice(), store.read(7))
    }

    @Test
    fun `a day horizon is never shown, so it falls back to the week`() {
        store.write(7, MotivationChoice(MotivationMode.GOALS, "", GoalHorizon.DAY))

        assertEquals(GoalHorizon.WEEK, store.read(7).horizon)
    }

    @Test
    fun `Quote mode needs a quote or words before it can be saved`() {
        assertFalse(MotivationChoice(MotivationMode.TEXT, "   ").ready)
        assertTrue(MotivationChoice(MotivationMode.TEXT, "Keep going").ready)
        assertTrue(MotivationChoice(MotivationMode.TEXT, "", quoteId = "q1").ready)
        assertTrue(MotivationChoice(MotivationMode.GOALS).ready)
    }

    @Test
    fun `a short phrase is drawn large and a long list small`() {
        val short = MotivationFit.size(listOf("Keep going"), widthDp = 250f, heightDp = 110f)
        val long = MotivationFit.size(List(8) { "A goal with a fairly long title $it" }, widthDp = 250f, heightDp = 110f)

        assertEquals(MotivationFit.MAX, short, 0f)
        assertTrue(long < short)
        assertTrue(long >= MotivationFit.MIN)
    }

    @Test
    fun `the size shrinks until the lines fit the widget`() {
        val lines = listOf("Free time is not wasted time")
        val size = MotivationFit.size(lines, widthDp = 180f, heightDp = 60f)

        assertTrue(MotivationFit.rows(lines, 180f, size) * size * 1.3f <= 60f)
        assertTrue(MotivationFit.rows(lines, 180f, size + 1f) * (size + 1f) * 1.3f > 60f)
    }
}
