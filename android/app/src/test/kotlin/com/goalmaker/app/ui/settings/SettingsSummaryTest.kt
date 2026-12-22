package com.goalmaker.app.ui.settings

import android.app.Application
import com.goalmaker.app.application.about.AppInfo
import com.goalmaker.app.application.auth.UnlockAvailability
import com.goalmaker.app.application.environment.BackendEnvironment
import com.goalmaker.app.application.update.UpdateCheckResult
import com.goalmaker.app.domain.design.DesignTokens
import com.goalmaker.app.domain.planning.QuietHours
import com.goalmaker.app.domain.settings.Appearance
import com.goalmaker.app.domain.settings.DialSettings
import com.goalmaker.app.domain.settings.ThemeMode
import com.goalmaker.app.domain.update.ReleaseArtifact
import com.goalmaker.app.domain.update.ReleaseManifest
import com.goalmaker.app.domain.update.ReleasePlatform
import com.goalmaker.app.domain.version.SemanticVersion
import java.io.File
import java.time.LocalTime
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.RuntimeEnvironment
import org.robolectric.annotation.Config

/** The line under each category says what it is set to now. */
@RunWith(RobolectricTestRunner::class)
@Config(application = Application::class)
class SettingsSummaryTest {
    private val resources = RuntimeEnvironment.getApplication().resources
    private val copy = object : SettingsCopy {
        override fun text(id: Int, vararg arguments: Any) = resources.getString(id, *arguments)
        override fun count(id: Int, count: Int) = resources.getQuantityString(id, count, count)
    }
    private val backend = BackendEnvironment("https://example.supabase.co", "key")
    private val release = AppInfo("1.20.0", isDevBuild = false, backend = backend, defaultBackend = backend)
    private val state = SettingsUiState(
        appearance = Appearance.DEFAULT,
        dayStartHour = 4,
        quietHours = QuietHours.OFF,
        planTomorrowReminder = LocalTime.of(20, 30),
        weeklyReviewReminder = null,
        weeklyReviewWeekday = 7,
        monthlyReviewReminder = null,
        themeId = "track",
        themes = DesignTokens.parse(File(System.getProperty("goalmaker.contracts")!!, "design/themes.json").readText()).themes,
        email = "alex@example.com",
        appLock = false,
        unlock = UnlockAvailability.READY,
        signingOut = false,
        unsyncedAtSignOut = null,
        update = UpdateUiState.Idle,
        appInfo = release,
        backendUrlDraft = "",
        backendKeyDraft = "",
    )

    private fun of(category: SettingsCategory, state: SettingsUiState = this.state, areas: Int = 4, tags: Int = 1) =
        SettingsSummary.of(category, state, areas, tags, copy)

    @Test
    fun `every category says something`() {
        SettingsCategory.entries.forEach { assertTrue(it.id, of(it).isNotBlank()) }
    }

    @Test
    fun `the account never shows its address in the list`() {
        assertEquals("Signed in", of(SettingsCategory.ACCOUNT))
        assertEquals("Signed in, app lock on", of(SettingsCategory.ACCOUNT, state.copy(appLock = true)))
        val local = state.copy(appInfo = release.copy(localOnly = true))
        assertEquals("On this phone only", of(SettingsCategory.ACCOUNT, local))
        assertEquals("On this phone only, app lock on", of(SettingsCategory.ACCOUNT, local.copy(appLock = true)))
    }

    @Test
    fun `appearance names the theme and the mode`() {
        assertEquals("Track, follows the system", of(SettingsCategory.APPEARANCE))
        val dark = state.copy(themeId = "electric", appearance = state.appearance.copy(mode = ThemeMode.DARK))
        assertEquals("Electric, dark", of(SettingsCategory.APPEARANCE, dark))
    }

    @Test
    fun `planning says when the day starts and the evening reminder`() {
        assertEquals("Day starts at 04:00, evening reminder at 20:30", of(SettingsCategory.PLANNING))
        assertEquals("Day starts at 04:00, evening reminder off", of(SettingsCategory.PLANNING, state.copy(planTomorrowReminder = null)))
    }

    @Test
    fun `the day dial says its hours and steps`() {
        val dial = DialSettings(wake = LocalTime.of(6, 30), bed = LocalTime.of(22, 0), snap = 5)
        assertEquals("06:30 to 22:00, 5 min steps", of(SettingsCategory.DAY_DIAL, state.copy(dial = dial)))
    }

    @Test
    fun `areas and tags are counted`() {
        assertEquals("4 areas, 1 tag", of(SettingsCategory.AREAS))
        assertEquals("1 area, 0 tags", of(SettingsCategory.AREAS, areas = 1, tags = 0))
    }

    @Test
    fun `updates names the version, and the new one with the accent mark while it waits`() {
        assertEquals("Version 1.20.0", of(SettingsCategory.UPDATES))
        assertFalse(SettingsSummary.needsAttention(SettingsCategory.UPDATES, state))

        val waiting = state.copy(waitingUpdate = AVAILABLE)
        assertEquals("Version 1.21.0 is ready", of(SettingsCategory.UPDATES, waiting))
        assertEquals(listOf(SettingsCategory.UPDATES), SettingsCategory.entries.filter { SettingsSummary.needsAttention(it, waiting) })
    }

    private companion object {
        val ARTIFACT = ReleaseArtifact(ReleasePlatform.ANDROID, "1.21.0/GoalMaker-1.21.0.apk", 100, "a".repeat(64))
        val AVAILABLE = UpdateCheckResult.Available(
            ReleaseManifest(SemanticVersion.parse("1.21.0")!!, 21, "2026-12-22T12:00:00Z", null, listOf(ARTIFACT)),
            ARTIFACT,
        )
    }
}
