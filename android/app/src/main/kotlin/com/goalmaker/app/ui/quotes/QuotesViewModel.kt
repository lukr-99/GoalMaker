package com.goalmaker.app.ui.quotes

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.goalmaker.app.application.planning.QuoteDraft
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteList
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/**
 * The Quotes place (docs/quotes.md, M11-02): the owner's quotes in their order, the form's adds and
 * edits, moving one up or down, and deleting with an undo.
 */
class QuotesViewModel(
    private val quotes: QuoteList,
    private val io: CoroutineDispatcher,
) : ViewModel() {

    private val undoEvents = MutableSharedFlow<QuoteUndo>(extraBufferCapacity = 4)

    val uiState: StateFlow<QuotesUiState> = quotes.watch().flowOn(io)
        .map { all -> QuotesUiState(loaded = true, quotes = all) }
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), QuotesUiState())

    /** Deletions the screen offers to undo. */
    val undo: SharedFlow<QuoteUndo> = undoEvents.asSharedFlow()

    /** Saves the form: a new quote when [initial] is null, else its new words. False with blank words. */
    suspend fun save(initial: QuoteItem?, draft: QuoteDraft): Boolean = withContext(io) {
        if (initial == null) quotes.add(draft) != null else quotes.update(initial.id, draft)
    }

    fun delete(quote: QuoteItem) {
        viewModelScope.launch(io) {
            if (quotes.delete(quote.id)) {
                undoEvents.tryEmit(QuoteUndo(quote.text) { viewModelScope.launch(io) { quotes.restore(quote.id) } })
            }
        }
    }

    /** Moves a quote one place up ([by] -1) or down ([by] 1). */
    fun move(quote: QuoteItem, by: Int) {
        viewModelScope.launch(io) { quotes.move(quote.id, by) }
    }
}
