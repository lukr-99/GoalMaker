package com.goalmaker.app.ui.quotes

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Add
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.MediumFlexibleTopAppBar
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarDuration
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.SnackbarResult
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.input.nestedscroll.nestedScroll
import androidx.compose.ui.platform.LocalResources
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.ui.components.AppSnackbarHost
import com.goalmaker.app.ui.components.ScreenTitle
import com.goalmaker.app.ui.nav.PlaceNavigationIcon
import com.goalmaker.app.ui.theme.AppTheme

/**
 * The Quotes place (docs/quotes.md, M11-02): a card per quote in the owner's order, and New quote at
 * the bottom. Delete asks first and can be undone. With no quotes yet it says how to add one and that
 * the Motivation widget can show it.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun QuotesScreen(
    viewModel: QuotesViewModel,
    onBack: (() -> Unit)?,
    actions: @Composable () -> Unit,
) {
    val state by viewModel.uiState.collectAsStateWithLifecycle()
    val scrollBehavior = TopAppBarDefaults.exitUntilCollapsedScrollBehavior()
    val snackbars = remember { SnackbarHostState() }
    val resources = LocalResources.current
    var adding by remember { mutableStateOf(false) }
    var editing by remember { mutableStateOf<QuoteItem?>(null) }
    var deleting by remember { mutableStateOf<QuoteItem?>(null) }

    LaunchedEffect(viewModel) {
        viewModel.undo.collect { event ->
            val result = snackbars.showSnackbar(
                resources.getString(R.string.quotes_deleted_message),
                actionLabel = resources.getString(R.string.lists_undo),
                duration = SnackbarDuration.Short,
            )
            if (result == SnackbarResult.ActionPerformed) event.undo()
        }
    }

    if (adding) QuoteSheet(viewModel, initial = null, onDismiss = { adding = false })
    editing?.let { quote -> QuoteSheet(viewModel, initial = quote, onDismiss = { editing = null }) }
    deleting?.let { quote ->
        AlertDialog(
            onDismissRequest = { deleting = null },
            title = { Text(stringResource(R.string.quotes_delete_question)) },
            text = { Text(quote.text, maxLines = 6, overflow = TextOverflow.Ellipsis) },
            confirmButton = {
                TextButton(onClick = {
                    deleting = null
                    viewModel.delete(quote)
                }) { Text(stringResource(R.string.quotes_delete), color = AppTheme.colors.danger) }
            },
            dismissButton = { TextButton(onClick = { deleting = null }) { Text(stringResource(R.string.quotes_cancel)) } },
        )
    }

    Scaffold(
        modifier = Modifier.nestedScroll(scrollBehavior.nestedScrollConnection),
        snackbarHost = { AppSnackbarHost(snackbars) },
        topBar = {
            MediumFlexibleTopAppBar(
                title = { ScreenTitle(stringResource(R.string.quotes_title)) },
                navigationIcon = { PlaceNavigationIcon(onBack) },
                actions = { actions() },
                scrollBehavior = scrollBehavior,
            )
        },
        floatingActionButton = {
            ExtendedFloatingActionButton(
                onClick = { adding = true },
                icon = { Icon(Icons.Outlined.Add, contentDescription = null) },
                text = { Text(stringResource(R.string.quotes_add)) },
            )
        },
    ) { padding ->
        if (!state.loaded) return@Scaffold
        LazyColumn(
            contentPadding = PaddingValues(start = AppTheme.density.pagePadding.dp, end = AppTheme.density.pagePadding.dp, top = 8.dp, bottom = 96.dp),
            verticalArrangement = Arrangement.spacedBy(AppTheme.density.rowGap.dp + 6.dp),
            modifier = Modifier.fillMaxSize().padding(padding),
        ) {
            if (state.quotes.isEmpty()) {
                item("empty") {
                    Text(
                        stringResource(R.string.quotes_empty),
                        style = MaterialTheme.typography.bodyLarge,
                        color = AppTheme.colors.textMuted,
                        modifier = Modifier.padding(8.dp),
                    )
                }
            }
            itemsIndexed(state.quotes, key = { _, quote -> quote.id }) { index, quote ->
                QuoteCard(
                    quote = quote,
                    canMoveUp = index > 0,
                    canMoveDown = index < state.quotes.lastIndex,
                    onEdit = { editing = quote },
                    onMove = { viewModel.move(quote, it) },
                    onDelete = { deleting = quote },
                    modifier = Modifier.animateItem(),
                )
            }
        }
    }
}
