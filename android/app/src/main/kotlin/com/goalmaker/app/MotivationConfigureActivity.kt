package com.goalmaker.app

import android.appwidget.AppWidgetManager
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.runtime.getValue
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.lifecycleScope
import com.goalmaker.app.composition.AppGraph
import com.goalmaker.app.ui.theme.GoalMakerTheme
import com.goalmaker.app.ui.widget.MotivationChoice
import com.goalmaker.app.ui.widget.MotivationConfigureScreen
import com.goalmaker.app.ui.widget.MotivationMode
import com.goalmaker.app.ui.widget.MotivationStore
import com.goalmaker.app.ui.widget.MotivationWidget
import kotlinx.coroutines.flow.emitAll
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/**
 * The Motivation widget's configure screen (docs/widgets.md, docs/quotes.md): the launcher opens it
 * when the widget is placed, and the widget opens it again on a tap while it shows a quote. What is
 * picked is kept for that one widget, on this device only; new words become a quote on Save.
 */
class MotivationConfigureActivity : ComponentActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        enableEdgeToEdge()
        super.onCreate(savedInstanceState)
        val widgetId = intent?.getIntExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, AppWidgetManager.INVALID_APPWIDGET_ID)
            ?: AppWidgetManager.INVALID_APPWIDGET_ID
        // Backing out of the first setup leaves the widget off the home screen, as Android expects.
        setResult(RESULT_CANCELED, result(widgetId))
        if (widgetId == AppWidgetManager.INVALID_APPWIDGET_ID) {
            finish()
            return
        }
        val graph = (application as GoalMakerApplication).graph
        val store = MotivationStore.of(this)
        val initial = store.read(widgetId)
        // The saved quotes to pick from, kept up to date; none while the replica would not open.
        val quotes = flow {
            if (graph.replicaOpened()) emitAll(graph.quotes.watch()) else emit(emptyList())
        }.flowOn(graph.io)
        setContent {
            val appearance by graph.settings.appearance.collectAsStateWithLifecycle()
            val saved by quotes.collectAsStateWithLifecycle(initialValue = null)
            GoalMakerTheme(graph.design, appearance, graph.logo) {
                MotivationConfigureScreen(
                    initial = initial,
                    quotes = saved,
                    onSave = { choice ->
                        lifecycleScope.launch {
                            store.write(widgetId, kept(graph, choice))
                            MotivationWidget.update(applicationContext, widgetId)
                            setResult(RESULT_OK, result(widgetId))
                            finish()
                        }
                    },
                    onCancel = ::finish,
                )
            }
        }
    }

    /**
     * New words typed in Quote mode join the Quotes list, so they are never kept only in the widget
     * (docs/quotes.md). Signed out, the widget keeps its copy until the copy after the next sign-in.
     */
    private suspend fun kept(graph: AppGraph, choice: MotivationChoice): MotivationChoice {
        if (choice.mode != MotivationMode.TEXT || choice.quoteId != null || choice.text.isBlank()) return choice
        if (!graph.replicaOpened()) return choice
        val quote = withContext(graph.io) { graph.motivationQuotes.keep(choice.text) } ?: return choice
        return choice.copy(quoteId = quote.id, text = quote.text)
    }

    private fun result(widgetId: Int) = Intent().putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, widgetId)

    companion object {
        /** What a Motivation widget showing the owner's words starts on a tap. */
        fun intent(context: Context, widgetId: Int): Intent =
            Intent(context, MotivationConfigureActivity::class.java)
                .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP)
                // One per widget, so two widgets never share a pending intent.
                .setData(Uri.parse("goalmaker-widget://motivation/$widgetId"))
                .putExtra(AppWidgetManager.EXTRA_APPWIDGET_ID, widgetId)
    }
}
