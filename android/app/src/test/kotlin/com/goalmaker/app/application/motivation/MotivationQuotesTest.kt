package com.goalmaker.app.application.motivation

import android.app.Application
import android.content.Context
import android.content.SharedPreferences
import com.goalmaker.app.application.planning.NewRows
import com.goalmaker.app.application.planning.ProjectRules
import com.goalmaker.app.application.planning.QuoteDraft
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteList
import com.goalmaker.app.data.replica.TestReplica
import com.goalmaker.app.ui.widget.MotivationMode
import com.goalmaker.app.ui.widget.MotivationStore
import java.time.Instant
import org.junit.After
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

/**
 * The one-time copy of the Motivation widgets' words into quotes (docs/quotes.md, M11-02), over a
 * real replica and the widgets' real store, with setups written the way 1.18 wrote them.
 */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class MotivationQuotesTest {
    private lateinit var test: TestReplica
    private lateinit var prefs: SharedPreferences
    private lateinit var store: MotivationStore
    private lateinit var quotes: QuoteList
    private lateinit var copy: MotivationQuotes
    private var owner: String? = TestReplica.OWNER

    @Before
    fun setUp() {
        test = TestReplica()
        val rows = NewRows(test.catalog, { owner }, { Instant.parse("2026-12-03T12:00:00Z") })
        quotes = QuoteList(test.replica, rows) {}
        prefs = RuntimeEnvironment.getApplication().getSharedPreferences("motivation_copy_test", Context.MODE_PRIVATE)
        prefs.edit().clear().commit()
        store = MotivationStore(prefs)
        copy = MotivationQuotes(quotes, store) { owner != null }
    }

    @After
    fun tearDown() = test.close()

    /** A widget's setup exactly as 1.18 wrote it: mode, text and horizon, no quote id. */
    private fun oldSetup(widgetId: Int, mode: String, text: String, horizon: String = "week") {
        prefs.edit()
            .putString("$widgetId.mode", mode)
            .putString("$widgetId.text", text)
            .putString("$widgetId.horizon", horizon)
            .commit()
    }

    @Test
    fun `new words become a quote made by the owner, and the widget points at it and keeps its words`() {
        oldSetup(7, "text", "Free time is not wasted time.\nRest counts.")

        assertTrue(copy.needed())
        assertEquals(listOf(7), copy.copyOld())

        val quote = quotes.all().single()
        assertEquals("Free time is not wasted time.\nRest counts.", quote.text)
        assertNull(quote.author)
        assertEquals(ProjectRules.OWNER, quote.madeBy)
        val choice = store.read(7)
        assertEquals(quote.id, choice.quoteId)
        assertEquals("Free time is not wasted time.\nRest counts.", choice.text)
        assertEquals(MotivationMode.TEXT, choice.mode)
        assertFalse(copy.needed())
    }

    @Test
    fun `words that are a quote already point at it, letter case and spaces aside`() {
        val kept = quotes.add(QuoteDraft("Free time is not wasted time", "A friend"))!!
        oldSetup(7, "text", "  free time is NOT\nwasted   time ")

        assertEquals(listOf(7), copy.copyOld())

        assertEquals(listOf(kept.id), quotes.all().map(QuoteItem::id))
        assertEquals(kept.id, store.read(7).quoteId)
        // The widget's own words stay exactly as they were.
        assertEquals("  free time is NOT\nwasted   time ", store.read(7).text)
    }

    @Test
    fun `two widgets with the same words make one quote`() {
        oldSetup(7, "text", "Keep going")
        oldSetup(9, "text", "keep  going")

        assertEquals(listOf(7, 9), copy.copyOld())

        val quote = quotes.all().single()
        assertEquals(quote.id, store.read(7).quoteId)
        assertEquals(quote.id, store.read(9).quoteId)
    }

    @Test
    fun `a widget already copied is left alone, so the copy can run at every start`() {
        oldSetup(7, "text", "Keep going")
        copy.copyOld()
        val first = store.read(7).quoteId

        assertEquals(emptyList<Int>(), copy.copyOld())

        assertEquals(1, quotes.all().size)
        assertEquals(first, store.read(7).quoteId)
    }

    @Test
    fun `a widget whose quote was deleted keeps pointing at it and is not copied again`() {
        oldSetup(7, "text", "Keep going")
        copy.copyOld()
        quotes.delete(quotes.all().single().id)

        assertEquals(emptyList<Int>(), copy.copyOld())

        assertTrue(quotes.all().isEmpty())
        assertEquals("Keep going", store.read(7).text)
    }

    @Test
    fun `goals widgets and widgets without words are left alone`() {
        oldSetup(7, "goals", "Words from before it showed goals", horizon = "month")
        oldSetup(8, "text", "   ")

        assertFalse(copy.needed())
        assertEquals(emptyList<Int>(), copy.copyOld())

        assertTrue(quotes.all().isEmpty())
        assertNull(store.read(7).quoteId)
        assertEquals("Words from before it showed goals", store.read(7).text)
        assertNull(store.read(8).quoteId)
    }

    @Test
    fun `signed out it does nothing, and copies after the sign-in`() {
        oldSetup(7, "text", "Keep going")
        owner = null

        assertFalse(copy.needed())
        assertEquals(emptyList<Int>(), copy.copyOld())
        assertTrue(quotes.all().isEmpty())
        assertNull(store.read(7).quoteId)
        assertEquals("Keep going", store.read(7).text)

        owner = TestReplica.OWNER
        assertEquals(listOf(7), copy.copyOld())
        assertEquals(quotes.all().single().id, store.read(7).quoteId)
    }

    @Test
    fun `words typed in the configure screen become a quote, or point at the same one`() {
        val kept = quotes.add(QuoteDraft("Keep going"))!!

        assertEquals(kept.id, copy.keep(" keep going ")!!.id)
        val added = copy.keep("Rest counts")!!
        assertEquals(listOf("Keep going", "Rest counts"), quotes.all().map(QuoteItem::text))
        assertEquals("Rest counts", added.text)
        assertNull(copy.keep("   "))

        owner = null
        assertNull(copy.keep("Signed out words"))
        assertEquals(2, quotes.all().size)
    }
}
