package com.goalmaker.app.ui.settings

import androidx.activity.compose.BackHandler
import androidx.compose.animation.AnimatedContent
import androidx.compose.foundation.ScrollState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.consumeWindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.imePadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.MediumFlexibleTopAppBar
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.input.nestedscroll.nestedScroll
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.domain.settings.SettingsPageRules
import com.goalmaker.app.ui.components.ScreenTitle
import com.goalmaker.app.ui.nav.NavTransitions
import com.goalmaker.app.ui.theme.AppTheme

/**
 * The list of categories and the page of the [open] one (contracts/vectors/settings.json). On a phone
 * they take turns, and Back from a page returns to the list where it was, with keyboard focus on the
 * row that was opened; from 720 dp they sit side by side. A page opens at its top.
 */
@Composable
fun SettingsPanes(
    open: SettingsCategory?,
    onOpen: (SettingsCategory?) -> Unit,
    categories: List<SettingsCategory>,
    onBack: () -> Unit,
    list: @Composable (SettingsListRows) -> Unit,
    page: @Composable (SettingsCategory) -> Unit,
) {
    // Kept above both, so the list is where it was after Back, and after the phone turns.
    val listScroll = rememberScrollState()
    val focus = remember { SettingsCategory.entries.associateWith { FocusRequester() } }
    BoxWithConstraints(Modifier.fillMaxSize()) {
        val sideBySide = maxWidth >= SettingsPageRules.SIDE_BY_SIDE_FROM.dp
        val shown = SettingsPageRules.shownPage(open, categories, sideBySide)
        // One scroll for the open page, kept above both layouts so turning the phone does not lose it. A page
        // that opens gets a new one; on Back the leaving page keeps its own until it is off the screen.
        var pageScroll by rememberSaveable(stateSaver = ScrollState.Saver) { mutableStateOf(ScrollState(0)) }
        var last by rememberSaveable { mutableStateOf(shown) }
        if (shown != last) {
            if (shown != null) pageScroll = ScrollState(0)
            last = shown
        }
        val rows = SettingsListRows(categories, shown, sideBySide, focus::getValue, onOpen)
        if (sideBySide) {
            SettingsBar(stringResource(R.string.settings_title), onBack) {
                Row(Modifier.fillMaxSize()) {
                    Box(Modifier.width(LIST_WIDTH)) { ListPane(listScroll) { list(rows) } }
                    Box(Modifier.weight(1f)) {
                        if (shown != null) key(shown) { PagePane(shown, pageScroll, titled = true) { page(shown) } }
                    }
                }
            }
        } else {
            BackHandler(enabled = SettingsPageRules.backCloses(shown, sideBySide = false)) { onOpen(null) }
            val motion = AppTheme.motion
            val reduced = AppTheme.reduceMotion
            val transitions = remember(motion, reduced) { NavTransitions(motion, reduced) }
            var left by remember { mutableStateOf<SettingsCategory?>(null) }
            LaunchedEffect(shown) {
                // In touch mode a row takes no focus, and then there is nothing to give back.
                if (shown == null) left?.let { runCatching { focus.getValue(it).requestFocus() } }
                left = shown
            }
            AnimatedContent(
                targetState = shown,
                transitionSpec = { if (targetState != null) transitions.forward() else transitions.back() },
                label = "settings page",
            ) { category ->
                if (category == null) {
                    SettingsBar(stringResource(R.string.settings_title), onBack) { ListPane(listScroll) { list(rows) } }
                } else {
                    SettingsBar(stringResource(category.title), { onOpen(null) }) { PagePane(category, pageScroll, titled = false) { page(category) } }
                }
            }
        }
    }
}

// A page is this wide at most; the list beside it has 300 dp of rows and its padding.
private val PAGE_WIDTH = 760.dp
private val LIST_WIDTH = 332.dp

@Composable
private fun SettingsBar(title: String, onBack: () -> Unit, content: @Composable () -> Unit) {
    val scrollBehavior = TopAppBarDefaults.exitUntilCollapsedScrollBehavior()
    Scaffold(
        modifier = Modifier.nestedScroll(scrollBehavior.nestedScrollConnection),
        topBar = {
            MediumFlexibleTopAppBar(
                title = { ScreenTitle(title) },
                navigationIcon = {
                    IconButton(onClick = onBack, modifier = Modifier.testTag("settings_back")) {
                        Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = stringResource(R.string.settings_back))
                    }
                },
                scrollBehavior = scrollBehavior,
            )
        },
    ) { padding ->
        Box(
            Modifier
                .fillMaxSize()
                .padding(padding)
                // The keyboard shrinks the page, so the field being typed in can scroll above it.
                .consumeWindowInsets(padding)
                .imePadding(),
        ) { content() }
    }
}

@Composable
private fun ListPane(scroll: ScrollState, content: @Composable () -> Unit) = Pane("settings_list", scroll, content)

/** One category's page: what it is for in a line, then its card. Beside the list it has its own heading; on a phone the bar has it. */
@Composable
private fun PagePane(category: SettingsCategory, scroll: ScrollState, titled: Boolean, content: @Composable () -> Unit) =
    Pane("settings_page_${category.id}", scroll) {
        Column(Modifier.fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(4.dp)) {
            if (titled) {
                Text(
                    AppTheme.headline(stringResource(category.title)),
                    style = MaterialTheme.typography.titleLarge,
                    color = AppTheme.colors.text,
                    modifier = Modifier.semantics { heading() },
                )
            }
            Text(stringResource(category.description), style = MaterialTheme.typography.bodyMedium, color = AppTheme.colors.textMuted)
        }
        content()
    }

@Composable
private fun Pane(tag: String, scroll: ScrollState, content: @Composable () -> Unit) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .testTag(tag)
            .verticalScroll(scroll)
            .padding(horizontal = 16.dp, vertical = 8.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Column(Modifier.widthIn(max = PAGE_WIDTH), verticalArrangement = Arrangement.spacedBy(12.dp)) { content() }
    }
}
