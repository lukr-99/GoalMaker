package com.goalmaker.app.ui.quotes

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.unit.dp
import com.goalmaker.app.R
import com.goalmaker.app.application.planning.QuoteDraft
import com.goalmaker.app.application.planning.QuoteItem
import com.goalmaker.app.application.planning.QuoteRules
import com.goalmaker.app.ui.components.ScreenTitle
import com.goalmaker.app.ui.theme.AppTheme
import kotlinx.coroutines.launch

/**
 * Adds a quote or edits one (docs/quotes.md): the words, on several lines if the owner likes, and who
 * said them or where they are from. The words are required.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
internal fun QuoteSheet(viewModel: QuotesViewModel, initial: QuoteItem?, onDismiss: () -> Unit) {
    val sheet = rememberModalBottomSheetState(skipPartiallyExpanded = true)
    val scope = rememberCoroutineScope()
    var text by rememberSaveable { mutableStateOf(initial?.text.orEmpty()) }
    var author by rememberSaveable { mutableStateOf(initial?.author.orEmpty()) }
    val canSave = text.isNotBlank()

    fun save() {
        if (!canSave) return
        scope.launch {
            if (viewModel.save(initial, QuoteDraft(text, author))) sheet.hide()
            onDismiss()
        }
    }

    ModalBottomSheet(onDismissRequest = onDismiss, sheetState = sheet) {
        Column(
            verticalArrangement = Arrangement.spacedBy(12.dp),
            modifier = Modifier
                .fillMaxWidth()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = AppTheme.density.pagePadding.dp)
                .padding(bottom = 16.dp)
                .navigationBarsPadding(),
        ) {
            ScreenTitle(stringResource(if (initial == null) R.string.quotes_add else R.string.quotes_edit_title))
            OutlinedTextField(
                value = text,
                onValueChange = { text = QuoteRules.cut(it, QuoteRules.MAX_TEXT) },
                label = { Text(stringResource(R.string.quotes_text_field)) },
                placeholder = { Text(stringResource(R.string.quotes_text_placeholder)) },
                minLines = 3,
                maxLines = 8,
                keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Sentences),
                modifier = Modifier.fillMaxWidth(),
            )
            OutlinedTextField(
                value = author,
                onValueChange = { author = QuoteRules.cut(it, QuoteRules.MAX_AUTHOR) },
                label = { Text(stringResource(R.string.quotes_author_field)) },
                supportingText = { Text(stringResource(R.string.quotes_author_hint)) },
                singleLine = true,
                keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Words),
                modifier = Modifier.fillMaxWidth(),
            )
            Row {
                Spacer(Modifier.weight(1f))
                Button(onClick = ::save, enabled = canSave) { Text(stringResource(R.string.quotes_save)) }
            }
        }
    }
}
