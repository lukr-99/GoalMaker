package com.goalmaker.app.ui.settings

import android.app.Application
import androidx.activity.compose.LocalOnBackPressedDispatcherOwner
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.requiredWidth
import androidx.compose.material3.Text
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.SemanticsActions
import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.test.SemanticsMatcher
import androidx.compose.ui.test.SemanticsNodeInteraction
import androidx.compose.ui.test.assert
import androidx.compose.ui.test.assertHeightIsAtLeast
import androidx.compose.ui.test.assertIsDisplayed
import androidx.compose.ui.test.assertIsNotSelected
import androidx.compose.ui.test.assertIsSelected
import androidx.compose.ui.test.hasText
import androidx.compose.ui.test.junit4.StateRestorationTester
import androidx.compose.ui.test.junit4.createComposeRule
import androidx.compose.ui.test.onNodeWithTag
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
import androidx.compose.ui.test.performSemanticsAction
import androidx.compose.ui.unit.dp
import com.goalmaker.app.ui.TestTheme
import com.goalmaker.app.ui.assertLaidOutIn
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode

/** The list, a page and Back, as an owner meets them: on a phone and side by side. */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class, qualifiers = "w360dp-h640dp")
@GraphicsMode(GraphicsMode.Mode.NATIVE)
class SettingsPanesTest {
    @get:Rule
    val rule = createComposeRule()

    private val restoration = StateRestorationTester(rule)
    private var left = 0
    private var width by mutableStateOf(360.dp)
    private var pressBack: () -> Unit = {}

    private fun show(open: SettingsCategory? = null, fontScale: Float = 1f) = restoration.setContent {
        val owner = LocalOnBackPressedDispatcherOwner.current
        pressBack = { rule.runOnUiThread { owner!!.onBackPressedDispatcher.onBackPressed() } }
        var shown by rememberSaveable { mutableStateOf(open) }
        TestTheme(fontScale) {
            Box(if (width > 360.dp) Modifier.requiredWidth(width) else Modifier) {
                SettingsPanes(
                    open = shown,
                    onOpen = { shown = it },
                    categories = SettingsCategory.visible(devBuild = true),
                    onBack = { left++ },
                    list = { rows -> SettingsCategoryList(rows, summary = { "summary of ${it.id}" }, attention = { false }) },
                    page = { category ->
                        Column {
                            Text("top of ${category.id}")
                            Text("", Modifier.height(1_500.dp))
                            Text("end of ${category.id}")
                        }
                    },
                )
            }
        }
    }

    private fun row(category: SettingsCategory) = rule.onNodeWithTag("settings_cat_${category.id}")
    private fun page(category: SettingsCategory) = rule.onNodeWithTag("settings_page_${category.id}")
    private fun SemanticsNodeInteraction.scrolled() = fetchSemanticsNode().config[SemanticsProperties.VerticalScrollAxisRange].value()

    @Test
    fun `every category opens its own page, and Back returns to the list`() {
        show()
        SettingsCategory.entries.forEach { category ->
            row(category).performScrollTo().performClick()
            page(category).assertIsDisplayed()
            rule.onNodeWithTag("settings_list").assertDoesNotExist()
            pressBack()
            rule.onNodeWithTag("settings_list").assertIsDisplayed()
        }
        assertEquals("Back from a page never leaves Settings", 0, left)
    }

    @Test
    fun `the list is where it was after Back, and a page opens at its top`() {
        show()
        row(SettingsCategory.DEVELOPER).performScrollTo()
        val before = rule.onNodeWithTag("settings_list").scrolled()
        assertTrue("the list has to scroll for this test", before > 0f)

        row(SettingsCategory.UPDATES).performClick()
        rule.onNodeWithText("end of updates").performScrollTo()
        rule.onNodeWithTag("settings_back").performClick()
        assertEquals(before, rule.onNodeWithTag("settings_list").scrolled())

        row(SettingsCategory.UPDATES).performClick()
        assertEquals(0f, page(SettingsCategory.UPDATES).scrolled())
    }

    @Test
    fun `the open page and its scroll survive the phone turning`() {
        show()
        row(SettingsCategory.PLANNING).performClick()
        rule.onNodeWithText("end of planning").performScrollTo()
        val before = page(SettingsCategory.PLANNING).scrolled()

        restoration.emulateSavedInstanceStateRestore()

        assertEquals(before, page(SettingsCategory.PLANNING).scrolled())
    }

    @Test
    fun `turning into the side by side layout and back keeps the page where it was`() {
        show()
        row(SettingsCategory.PLANNING).performClick()
        rule.onNodeWithText("end of planning").performScrollTo()
        assertTrue(page(SettingsCategory.PLANNING).scrolled() > 0f)
        page(SettingsCategory.PLANNING).performSemanticsAction(SemanticsActions.ScrollBy) { it(0f, -300f) }
        rule.waitForIdle()
        val before = page(SettingsCategory.PLANNING).scrolled()

        width = 900.dp
        rule.waitForIdle()
        rule.onNodeWithTag("settings_list").assertExists()
        assertEquals(before, page(SettingsCategory.PLANNING).scrolled())

        width = 360.dp
        rule.waitForIdle()
        rule.onNodeWithTag("settings_list").assertDoesNotExist()
        assertEquals(before, page(SettingsCategory.PLANNING).scrolled())
    }

    @Test
    fun `a deep link opens its page with the list behind it, and the list's Back leaves Settings`() {
        show(open = SettingsCategory.UPDATES)
        page(SettingsCategory.UPDATES).assertIsDisplayed()
        pressBack()
        rule.onNodeWithTag("settings_list").assertIsDisplayed()
        rule.onNodeWithTag("settings_back").performClick()
        assertEquals(1, left)
    }

    @Test
    fun `on a phone a row is one plain button that says its title and summary`() {
        show()
        row(SettingsCategory.ACCOUNT)
            .assertHeightIsAtLeast(64.dp)
            .assert(hasText("Account"))
            .assert(hasText("summary of account"))
            .assert(SemanticsMatcher.expectValue(SemanticsProperties.Role, Role.Button))
            .assert(SemanticsMatcher.keyNotDefined(SemanticsProperties.Selected))
    }

    @Test
    fun `at the largest text size a row keeps its words inside the screen`() {
        show(fontScale = 2f)
        row(SettingsCategory.PLANNING).performScrollTo().assertLaidOutIn(rule.onNodeWithTag("settings_list"))
        rule.onNodeWithText("summary of planning", useUnmergedTree = true).assertLaidOutIn(row(SettingsCategory.PLANNING))
    }

    @Test
    @Config(qualifiers = "w900dp-h600dp")
    fun `side by side the first page is open, its row is selected, and Back leaves Settings`() {
        show()
        page(SettingsCategory.ACCOUNT).assertIsDisplayed()
        row(SettingsCategory.ACCOUNT).assertIsSelected()

        row(SettingsCategory.APPEARANCE).performClick()
        page(SettingsCategory.APPEARANCE).assertIsDisplayed()
        page(SettingsCategory.ACCOUNT).assertDoesNotExist()
        row(SettingsCategory.APPEARANCE).assertIsSelected()
        row(SettingsCategory.ACCOUNT).assertIsNotSelected()
        rule.onNodeWithTag("settings_list").assertIsDisplayed()

        rule.onNodeWithTag("settings_back").performClick()
        assertEquals(1, left)
    }
}
