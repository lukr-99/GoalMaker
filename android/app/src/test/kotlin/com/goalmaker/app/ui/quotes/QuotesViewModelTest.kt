package com.goalmaker.app.ui.quotes

import android.app.Application
import android.os.Looper
import com.goalmaker.app.application.planning.NewRows
import com.goalmaker.app.application.planning.QuoteDraft
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteList
import com.goalmaker.app.data.replica.TestReplica
import java.time.Instant
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import kotlinx.coroutines.test.runTest
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.Shadows.shadowOf
import org.robolectric.annotation.Config

/** The Quotes place over a real replica: the order, the form, moving and the undo after a delete (M11-02). */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class QuotesViewModelTest {
    private lateinit var test: TestReplica
    private lateinit var quotes: QuoteList
    private lateinit var viewModel: QuotesViewModel

    @Before
    fun setUp() {
        test = TestReplica()
        val rows = NewRows(test.catalog, { TestReplica.OWNER }, { Instant.parse("2026-12-03T12:00:00Z") })
        quotes = QuoteList(test.replica, rows) {}
        viewModel = QuotesViewModel(quotes, Dispatchers.Unconfined)
    }

    @After
    fun tearDown() = test.close()

    @Test
    fun `the form adds and edits quotes, and refuses blank words`() = runTest {
        assertTrue(viewModel.save(null, QuoteDraft("Free time is wasted", "Me")))
        val saved = quotes.all().single()

        assertTrue(viewModel.save(saved, QuoteDraft("Free time is not wasted time", "A friend")))
        assertFalse(viewModel.save(null, QuoteDraft("   ")))

        val state = viewModel.uiState.first { it.loaded }
        assertEquals(listOf("Free time is not wasted time"), state.quotes.map(QuoteItem::text))
        assertEquals("A friend", state.quotes.single().author)
    }

    @Test
    fun `deleting offers an undo that brings it back, and moving swaps neighbours`() = runTest {
        val a = quotes.add(QuoteDraft("A"))!!
        val b = quotes.add(QuoteDraft("B"))!!
        val undo = mutableListOf<QuoteUndo>()
        val collecting = CoroutineScope(Dispatchers.Unconfined).launch { viewModel.undo.collect { undo += it } }

        viewModel.move(b, -1)
        shadowOf(Looper.getMainLooper()).idle()
        assertEquals(listOf(b.id, a.id), quotes.all().map(QuoteItem::id))

        viewModel.delete(a)
        shadowOf(Looper.getMainLooper()).idle()
        assertEquals(listOf(b.id), quotes.all().map(QuoteItem::id))
        assertEquals("A", undo.single().text)

        undo.single().undo()
        shadowOf(Looper.getMainLooper()).idle()
        assertEquals(listOf(b.id, a.id), quotes.all().map(QuoteItem::id))
        collecting.cancel()
    }
}
