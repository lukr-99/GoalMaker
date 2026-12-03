package com.goalmaker.app.application.planning

import android.app.Application
import com.goalmaker.app.data.replica.TestReplica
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
import org.robolectric.annotation.Config

/** Quotes on a real replica (docs/quotes.md, M11-01). */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class QuoteListTest {
    private lateinit var test: TestReplica
    private lateinit var quotes: QuoteList
    private var owner: String? = TestReplica.OWNER
    private var syncs = 0

    @Before
    fun setUp() {
        test = TestReplica()
        val rows = NewRows(test.catalog, { owner }, { Instant.parse("2026-12-03T12:00:00Z") })
        quotes = QuoteList(test.replica, rows) { syncs++ }
    }

    @After
    fun tearDown() = test.close()

    @Test
    fun `a new quote is cleaned, made by the owner and goes last`() {
        val free = quotes.add(QuoteDraft("  Free time is not wasted time \n", " A friend "))!!
        val keep = quotes.add(QuoteDraft("Keep going", "   "))!!

        assertEquals("Free time is not wasted time", free.text)
        assertEquals("A friend", free.author)
        assertNull(keep.author)
        assertEquals(ProjectRules.OWNER, free.madeBy)
        assertTrue(keep.position > free.position)
        assertEquals(listOf(free.id, keep.id), quotes.all().map(QuoteItem::id))
        // Both go up with the next sync.
        assertEquals(2, test.replica.pendingCount())
        assertEquals(2, syncs)
    }

    @Test
    fun `blank words are refused, and nothing is written signed out`() {
        assertNull(quotes.add(QuoteDraft(" \n ", "Someone")))
        owner = null
        assertNull(quotes.add(QuoteDraft("Keep going")))
        assertTrue(quotes.all().isEmpty())
    }

    @Test
    fun `Claude's quotes say so`() {
        val quote = quotes.add(QuoteDraft("Rest counts"), madeBy = ProjectRules.CLAUDE)!!

        assertEquals(ProjectRules.CLAUDE, quotes.get(quote.id)!!.madeBy)
    }

    @Test
    fun `an edit changes the words and the author, and keeps line breaks`() {
        val quote = quotes.add(QuoteDraft("Free time is wasted", "Me"))!!

        assertTrue(quotes.update(quote.id, QuoteDraft("Free time\nis not wasted time", " ")))
        assertFalse(quotes.update(quote.id, QuoteDraft("   ")))
        assertFalse(quotes.update("missing", QuoteDraft("Words")))

        val edited = quotes.get(quote.id)!!
        assertEquals("Free time\nis not wasted time", edited.text)
        assertNull(edited.author)
    }

    @Test
    fun `a deleted quote leaves the list and comes back on restore`() {
        val quote = quotes.add(QuoteDraft("Keep going"))!!

        assertTrue(quotes.delete(quote.id))
        assertNull(quotes.get(quote.id))
        assertTrue(quotes.all().isEmpty())
        assertFalse(quotes.delete(quote.id))
        assertFalse(quotes.update(quote.id, QuoteDraft("Other")))

        assertTrue(quotes.restore(quote.id))
        assertEquals(listOf(quote.id), quotes.all().map(QuoteItem::id))
        assertFalse(quotes.restore(quote.id))
    }

    @Test
    fun `move up and move down change the order, and stop at the ends`() {
        val a = quotes.add(QuoteDraft("A"))!!
        val b = quotes.add(QuoteDraft("B"))!!
        val c = quotes.add(QuoteDraft("C"))!!

        assertTrue(quotes.move(c.id, -1))
        assertEquals(listOf("A", "C", "B"), quotes.all().map(QuoteItem::text))
        assertTrue(quotes.move(a.id, 1))
        assertEquals(listOf("C", "A", "B"), quotes.all().map(QuoteItem::text))
        assertFalse(quotes.move(c.id, -1))
        assertFalse(quotes.move(b.id, 1))
        assertFalse(quotes.move("missing", 1))
        assertFalse(quotes.reorder(listOf("missing")))
    }

    @Test
    fun `a new quote goes after the moved ones`() {
        val a = quotes.add(QuoteDraft("A"))!!
        quotes.add(QuoteDraft("B"))
        quotes.move(a.id, 1)

        quotes.add(QuoteDraft("C"))

        assertEquals(listOf("B", "A", "C"), quotes.all().map(QuoteItem::text))
    }
}
