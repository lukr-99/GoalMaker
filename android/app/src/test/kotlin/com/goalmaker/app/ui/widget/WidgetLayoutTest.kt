package com.goalmaker.app.ui.widget

import android.app.Application
import android.content.Context
import android.view.View
import android.view.ViewGroup
import android.widget.FrameLayout
import android.widget.GridView
import android.widget.ListView
import android.widget.TextView
import androidx.compose.runtime.Composable
import androidx.compose.ui.unit.DpSize
import androidx.compose.ui.unit.dp
import androidx.glance.ExperimentalGlanceApi
import androidx.glance.GlanceId
import androidx.glance.appwidget.GlanceAppWidget
import androidx.glance.appwidget.compose
import androidx.glance.appwidget.provideContent
import kotlinx.coroutines.test.runTest
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode

/**
 * Lays the widgets out the way a launcher does (RemoteViews applied to a view of the widget's size),
 * so a row that is composed but pushed out of sight fails here. In 1.9.1 a Spacer with only padding
 * took the whole widget, and Today and Habits showed their header over an empty card. Native graphics
 * give the text its real height, so a row cut off at the bottom fails too.
 * Robolectric does not fill a widget's scrolling list, so the Focus widget's list is checked only for
 * its place.
 */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@OptIn(ExperimentalGlanceApi::class)
class WidgetLayoutTest {
    private val context: Context = RuntimeEnvironment.getApplication()
    private val skin = WidgetSkin(
        background = 0xFF15121F.toInt(),
        surface = 0xFF1F1B2E.toInt(),
        text = 0xFFF2EEFF.toInt(),
        textMuted = 0xFFB0A8C8.toInt(),
        accent = 0xFFFF7A59.toInt(),
    )

    @Test
    fun `the Today widget shows its tasks under the header`() = runTest {
        val tasks = listOf(
            WidgetTask("1", "Review the widget bug report", topPriority = true),
            WidgetTask("2", "Dentist", time = "15:30"),
            WidgetTask("3", "Buy oat milk"),
        )
        val root = layOut { TodayWidget().Content(context, skin, tasks, done = 1, total = 4) }

        listOf("Review the widget bug report", "Dentist", "15:30", "Buy oat milk").forEach { assertVisible(root, it) }
    }

    @Test
    fun `the Today widget says so when nothing is left`() = runTest {
        val root = layOut { TodayWidget().Content(context, skin, emptyList(), done = 0, total = 0) }

        assertVisible(root, "Today")
        assertVisible(root, "Nothing planned today.")
        assertTrue("an empty day has no count", texts(root).none { it.text.contains(" of ") })
    }

    @Test
    fun `the Today widget says the day is done when every task is`() = runTest {
        val root = layOut { TodayWidget().Content(context, skin, emptyList(), done = 3, total = 3) }

        assertVisible(root, "Today · 3 of 3 done")
        assertVisible(root, "All done for today.")
    }

    @Test
    fun `the Habits widget lists its habits under the header`() = runTest {
        val habits = listOf(
            WidgetHabit("1", "Meditate", "🧘", ring = 0.0, done = false),
            WidgetHabit("2", "Drink water", "💧", ring = 0.4, done = false, count = "3/8"),
            WidgetHabit("3", "Coffee", "☕", ring = 0.5, done = false, left = false, count = "1/2"),
        )
        val root = layOut { HabitsWidget().Content(context, skin, habits) }

        assertVisible(root, context.getString(com.goalmaker.app.R.string.widget_habits_header, 2))
        listOf("Meditate", "Drink water", "3/8", "Coffee", "1/2").forEach { assertVisible(root, it) }
        assertTrue("nothing is hidden", texts(root).none { it.text.contains("more") })
    }

    // A tap on a scrolling list's row goes through Glance's trampoline activity, and on the owner's
    // phone it never arrived (GM-126). Plain rows take the tap themselves, as Today's rows do.
    @Test
    fun `each habit row takes its own tap, outside any scrolling list`() = runTest {
        val habits = (1..6).map { WidgetHabit("$it", "Habit $it", "", ring = 0.0, done = false) }
        listOf(DpSize(180.dp, 250.dp), DpSize(300.dp, 180.dp)).forEach { size ->
            val root = layOut(size) { HabitsWidget().Content(context, skin, habits) }

            assertTrue("no list at $size", views<ListView>(root).isEmpty() && views<GridView>(root).isEmpty())
            val outer = root.getChildAt(0)
            texts(root).filter { it.text.startsWith("Habit ") }.forEach { name ->
                assertTrue("'${name.text}' has a tap of its own at $size", tapTarget(name, root) !== outer)
            }
        }
    }

    @Test
    fun `a compact habit tile keeps its count when the name is long`() = runTest {
        val habit = WidgetHabit("1", "Water the plants on the balcony", "🌱", ring = 0.4, done = false, count = "2 of 5")
        val tile = layOut(DpSize(120.dp, 40.dp)) { HabitsWidget().HabitRow(habit, skin, context, compact = true) }

        assertVisible(tile, "2 of 5")
        val count = texts(tile).first { it.text.toString() == "2 of 5" }
        assertTrue("the count stays inside the tile", count.positionIn(tile)[0] + count.width <= tile.width)
    }

    @Test
    fun `the Habits widget says so when there are no habits today`() = runTest {
        val root = layOut { HabitsWidget().Content(context, skin, emptyList()) }

        assertVisible(root, context.getString(com.goalmaker.app.R.string.widget_habits_empty))
    }

    @Test
    fun `a wide Habits widget with many habits lays them out in two columns`() = runTest {
        val habits = (1..8).map { WidgetHabit("$it", "Habit $it", "", ring = 0.0, done = false) }
        val root = layOut(DpSize(300.dp, 200.dp)) { HabitsWidget().Content(context, skin, habits) }

        habits.forEach { assertVisible(root, it.name) }
        val first = texts(root).first { it.text.toString() == "Habit 1" }.positionIn(root)
        val second = texts(root).first { it.text.toString() == "Habit 2" }.positionIn(root)
        assertEquals("the second habit sits beside the first", first[1], second[1])
        assertTrue("in the right column", second[0] > first[0])
    }

    @Test
    fun `a narrow Habits widget keeps one column and counts the habits that do not fit`() = runTest {
        val habits = (1..10).map { WidgetHabit("$it", "Habit $it", "", ring = 0.0, done = false) }
        val root = layOut(DpSize(180.dp, 200.dp)) { HabitsWidget().Content(context, skin, habits) }

        val fit = WidgetContent.habitFit(habits.size, 180f, 200f)
        assertEquals(1, fit.columns)
        assertTrue("some are hidden at this size", fit.hidden > 0)
        habits.take(fit.shown).forEach { assertVisible(root, it.name) }
        assertTrue("the rest are not drawn", texts(root).none { it.text.toString() == "Habit ${fit.shown + 1}" })
        assertVisible(root, context.getString(com.goalmaker.app.R.string.widget_habits_more, fit.hidden))
    }

    @Test
    fun `the Focus widget scrolls its board and says how many are out of sight`() = runTest {
        val tasks = (1..20).map { WidgetTask("$it", "Item $it") }
        val root = layOut(DpSize(250.dp, 200.dp)) { FocusWidget().Content(context, skin, tasks) }

        val list = views<ListView>(root).single()
        assertTrue("the list takes the room above the line (height ${list.height})", list.height > root.height / 3)
        val hidden = WidgetContent.focusFit(tasks.size, 200f).hidden
        assertTrue("some are hidden at this size", hidden > 0)
        assertVisible(root, context.getString(com.goalmaker.app.R.string.widget_focus_more, hidden))
    }

    @Test
    fun `a tall Focus widget with a short board has no more line`() = runTest {
        val tasks = (1..5).map { WidgetTask("$it", "Item $it") }
        val root = layOut(DpSize(250.dp, 400.dp)) { FocusWidget().Content(context, skin, tasks) }

        assertTrue("nothing is hidden", texts(root).none { it.text.contains("more") })
    }

    /** Composes [content] at [size] (the Today widget's default 3 by 3) and lays it out like a launcher. */
    private suspend fun layOut(size: DpSize = DpSize(250.dp, 250.dp), content: @Composable () -> Unit): ViewGroup {
        val widget = object : GlanceAppWidget() {
            override suspend fun provideGlance(context: Context, id: GlanceId) = provideContent { content() }
        }
        val views = widget.compose(context, size = size)
        val density = context.resources.displayMetrics.density
        val width = (size.width.value * density).toInt()
        val height = (size.height.value * density).toInt()
        val host = FrameLayout(context)
        host.addView(views.apply(context, host))
        host.measure(
            View.MeasureSpec.makeMeasureSpec(width, View.MeasureSpec.EXACTLY),
            View.MeasureSpec.makeMeasureSpec(height, View.MeasureSpec.EXACTLY),
        )
        host.layout(0, 0, width, height)
        return host
    }

    private fun assertVisible(root: ViewGroup, text: String) {
        val view = texts(root).firstOrNull { it.text.toString() == text }
        assertTrue("'$text' is not drawn at all", view != null)
        val place = view!!.positionIn(root)
        val inside = view!!.visibility == View.VISIBLE && view.height > 0 && place[1] + view.height <= root.height
        assertTrue("'$text' is drawn out of sight (top ${place[1]}, height ${view.height}, widget ${root.height})", inside)
    }

    /** The nearest view, from [view] up, that takes a tap. */
    private fun tapTarget(view: View, root: ViewGroup): View? {
        var at: View = view
        while (at !== root) {
            if (at.hasOnClickListeners()) return at
            at = at.parent as View
        }
        return null
    }

    private inline fun <reified T : View> views(group: ViewGroup): List<T> = all(group).filterIsInstance<T>()

    private fun all(group: ViewGroup): List<View> = (0 until group.childCount).flatMap { index ->
        val child = group.getChildAt(index)
        listOf(child) + ((child as? ViewGroup)?.let(::all) ?: emptyList())
    }

    private fun texts(group: ViewGroup): List<TextView> = (0 until group.childCount).flatMap { index ->
        when (val child = group.getChildAt(index)) {
            is TextView -> listOf(child)
            is ViewGroup -> texts(child)
            else -> emptyList()
        }
    }

    /** The view's top left corner relative to [root], from the laid-out positions. */
    private fun View.positionIn(root: ViewGroup): IntArray {
        var x = 0
        var y = 0
        var view: View = this
        while (view !== root) {
            x += view.left
            y += view.top
            view = view.parent as View
        }
        return intArrayOf(x, y)
    }
}
