package com.goalmaker.app.data.settings

import android.content.SharedPreferences
import androidx.core.content.edit
import com.goalmaker.app.application.environment.BackendEnvironment
import com.goalmaker.app.application.planning.ProjectRules
import com.goalmaker.app.application.planning.WantReminder
import com.goalmaker.app.application.planning.WhyFrequency
import com.goalmaker.app.application.settings.SettingsStore
import com.goalmaker.app.domain.navigation.DeviceKind
import com.goalmaker.app.domain.navigation.PlaceRules
import com.goalmaker.app.domain.planning.PlanningDay
import com.goalmaker.app.domain.planning.QuietHours
import com.goalmaker.app.domain.planning.ReviewReminder
import com.goalmaker.app.domain.planning.RitualReminder
import com.goalmaker.app.domain.settings.Appearance
import com.goalmaker.app.domain.settings.BoardView
import com.goalmaker.app.domain.settings.ComposerMode
import com.goalmaker.app.domain.settings.DialSettings
import com.goalmaker.app.domain.settings.GoalsView
import com.goalmaker.app.domain.settings.PickedDaysAdd
import com.goalmaker.app.domain.update.UpdatePostponement
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import java.time.Instant
import java.time.LocalTime
import java.util.UUID

/** [SettingsStore] in private SharedPreferences. None of this is synced or backed up. */
class SharedPreferencesSettingsStore(private val preferences: SharedPreferences) : SettingsStore {

    private val current = MutableStateFlow(readAppearance())
    override val appearance: StateFlow<Appearance> = current.asStateFlow()

    override fun updateAppearance(change: (Appearance) -> Appearance) {
        current.update { before ->
            change(before).also { after ->
                preferences.edit {
                    putString(THEME, after.themeId)
                    putString(THEME_MODE, after.mode.name)
                    putBoolean(PURE_BLACK, after.pureBlack)
                    putString(REDUCE_MOTION, after.reduceMotion.name)
                    putBoolean(COMPLETION_SOUND, after.completionSound)
                    putBoolean(COMPACT_HABITS, after.compactHabits)
                }
            }
        }
    }

    private val startHour = MutableStateFlow(
        preferences.getInt(DAY_START_HOUR, PlanningDay.DEFAULT_START_HOUR).coerceIn(PlanningDay.START_HOURS),
    )
    override val dayStartHour: StateFlow<Int> = startHour.asStateFlow()

    override fun setDayStartHour(hour: Int) {
        val valid = hour.coerceIn(PlanningDay.START_HOURS)
        preferences.edit { putInt(DAY_START_HOUR, valid) }
        startHour.value = valid
    }

    private val dialSettings = MutableStateFlow(readDial())
    override val dial: StateFlow<DialSettings> = dialSettings.asStateFlow()

    override fun setDial(settings: DialSettings) {
        preferences.edit {
            putInt(DIAL_WAKE, settings.wake.toSecondOfDay())
            putInt(DIAL_BED, settings.bed.toSecondOfDay())
            putInt(DIAL_SNAP, settings.snap)
            putBoolean(DIAL_MAKE_ROOM, settings.makeRoom)
        }
        dialSettings.value = settings
    }

    private fun readDial(): DialSettings {
        fun time(key: String, unset: LocalTime) =
            LocalTime.ofSecondOfDay(preferences.getInt(key, unset.toSecondOfDay()).toLong().coerceIn(0, SECONDS_PER_DAY - 1L))
        return DialSettings(
            wake = time(DIAL_WAKE, DialSettings.DEFAULT.wake),
            bed = time(DIAL_BED, DialSettings.DEFAULT.bed),
            snap = preferences.getInt(DIAL_SNAP, DialSettings.DEFAULT.snap).takeIf { it in DialSettings.SNAPS } ?: DialSettings.DEFAULT.snap,
            makeRoom = preferences.getBoolean(DIAL_MAKE_ROOM, DialSettings.DEFAULT.makeRoom),
        )
    }

    private val quiet = MutableStateFlow(readQuietHours())
    override val quietHours: StateFlow<QuietHours> = quiet.asStateFlow()

    override fun setQuietHours(window: QuietHours) {
        preferences.edit {
            putInt(QUIET_START, window.start.toSecondOfDay())
            putInt(QUIET_END, window.end.toSecondOfDay())
        }
        quiet.value = window
    }

    private val planTomorrow = MutableStateFlow(readPlanTomorrow())
    private val weeklyReview = MutableStateFlow(readReviewTime(WEEKLY_REVIEW_AT))
    private val weeklyReviewDay = MutableStateFlow(preferences.getInt(WEEKLY_REVIEW_DAY, ReviewReminder.DEFAULT_WEEKDAY))
    private val monthlyReview = MutableStateFlow(readReviewTime(MONTHLY_REVIEW_AT))
    override val planTomorrowReminder: StateFlow<LocalTime?> = planTomorrow.asStateFlow()

    override val weeklyReviewReminder: StateFlow<LocalTime?> = weeklyReview.asStateFlow()

    override val weeklyReviewWeekday: StateFlow<Int> = weeklyReviewDay.asStateFlow()

    override val monthlyReviewReminder: StateFlow<LocalTime?> = monthlyReview.asStateFlow()

    override fun setWeeklyReviewReminder(time: LocalTime?) {
        preferences.edit { putInt(WEEKLY_REVIEW_AT, time?.toSecondOfDay() ?: OFF) }
        weeklyReview.value = time
    }

    override fun setWeeklyReviewWeekday(weekday: Int) {
        val kept = weekday.coerceIn(1, 7)
        preferences.edit { putInt(WEEKLY_REVIEW_DAY, kept) }
        weeklyReviewDay.value = kept
    }

    override fun setMonthlyReviewReminder(time: LocalTime?) {
        preferences.edit { putInt(MONTHLY_REVIEW_AT, time?.toSecondOfDay() ?: OFF) }
        monthlyReview.value = time
    }

    private val wantsReady = MutableStateFlow(
        preferences.getInt(WANTS_READY_AT, WantReminder.DEFAULT_TIME.toSecondOfDay()).takeIf { it != OFF }
            ?.let { LocalTime.ofSecondOfDay(it.toLong().coerceIn(0, SECONDS_PER_DAY - 1L)) },
    )
    override val wantsReadyReminder: StateFlow<LocalTime?> = wantsReady.asStateFlow()

    override fun setWantsReadyReminder(time: LocalTime?) {
        preferences.edit { putInt(WANTS_READY_AT, time?.toSecondOfDay() ?: OFF) }
        wantsReady.value = time
    }

    private val why = MutableStateFlow(WhyFrequency.of(preferences.getString(WHY_REMINDER, null)))
    override val whyReminder: StateFlow<WhyFrequency> = why.asStateFlow()

    override fun setWhyReminder(frequency: WhyFrequency) {
        preferences.edit { putString(WHY_REMINDER, frequency.key) }
        why.value = frequency
    }

    override fun setPlanTomorrowReminder(time: LocalTime?) {
        preferences.edit { putInt(PLAN_TOMORROW_AT, time?.toSecondOfDay() ?: OFF) }
        planTomorrow.value = time
    }

    private val pinned = MutableStateFlow(readPins())
    override val pins: StateFlow<List<String>> = pinned.asStateFlow()

    override fun setPins(pins: List<String>) {
        val kept = PlaceRules.stored(pins, DeviceKind.PHONE)
        preferences.edit { putString(PINS, kept.joinToString(",")) }
        pinned.value = kept
    }

    private val view = MutableStateFlow(enumOrDefault(preferences.getString(BOARD_VIEW, null), BoardView.COLUMNS))
    override val boardView: StateFlow<BoardView> = view.asStateFlow()

    override fun setBoardView(view: BoardView) {
        preferences.edit { putString(BOARD_VIEW, view.name) }
        this.view.value = view
    }

    private val collapsed = MutableStateFlow(readCollapsedColumns())
    override val collapsedColumns: StateFlow<Set<String>> = collapsed.asStateFlow()

    override fun setCollapsedColumns(columns: Set<String>) {
        val kept = columns.filterTo(LinkedHashSet()) { it in ProjectRules.BOARD_COLUMNS }
        preferences.edit { putString(COLLAPSED_COLUMNS, kept.joinToString(",")) }
        collapsed.value = kept
    }

    private val goals = MutableStateFlow(enumOrDefault(preferences.getString(GOALS_VIEW, null), GoalsView.LADDER))
    override val goalsView: StateFlow<GoalsView> = goals.asStateFlow()

    override fun setGoalsView(view: GoalsView) {
        preferences.edit { putString(GOALS_VIEW, view.name) }
        goals.value = view
    }

    private val pickedAdd = MutableStateFlow(enumOrDefault(preferences.getString(PICKED_DAYS_ADD, null), PickedDaysAdd.ONE_EVENT))
    override val pickedDaysAdd: StateFlow<PickedDaysAdd> = pickedAdd.asStateFlow()

    override fun setPickedDaysAdd(choice: PickedDaysAdd) {
        preferences.edit { putString(PICKED_DAYS_ADD, choice.name) }
        pickedAdd.value = choice
    }

    private val newYear = MutableStateFlow(preferences.getInt(NEW_YEAR_DISMISSED, 0).takeIf { it > 0 })
    override val newYearDismissed: StateFlow<Int?> = newYear.asStateFlow()

    override fun setNewYearDismissed(year: Int) {
        preferences.edit { putInt(NEW_YEAR_DISMISSED, year) }
        newYear.value = year
    }

    private val mode = MutableStateFlow(enumOrDefault(preferences.getString(COMPOSER_MODE, null), ComposerMode.QUICK_ADD))
    override val composerMode: StateFlow<ComposerMode> = mode.asStateFlow()

    override fun setComposerMode(mode: ComposerMode) {
        preferences.edit { putString(COMPOSER_MODE, mode.name) }
        this.mode.value = mode
    }

    private val lock = MutableStateFlow(preferences.getBoolean(APP_LOCK, false))
    override val appLock: StateFlow<Boolean> = lock.asStateFlow()

    override fun setAppLock(on: Boolean) {
        preferences.edit { putBoolean(APP_LOCK, on) }
        lock.value = on
    }

    override fun remindedUntil(): Instant? =
        preferences.getLong(REMINDED_UNTIL, -1L).takeIf { it >= 0 }?.let(Instant::ofEpochMilli)

    override fun setRemindedUntil(instant: Instant) {
        preferences.edit { putLong(REMINDED_UNTIL, instant.toEpochMilli()) }
    }

    // Committed at once, so the id never changes once a row carries it.
    override fun tallyDevice(): String = preferences.getString(TALLY_DEVICE, null) ?: UUID.randomUUID().toString().also { id ->
        preferences.edit(commit = true) { putString(TALLY_DEVICE, id) }
    }

    private val tally = MutableStateFlow(preferences.getBoolean(TALLY_ON, false))
    override val tallyOn: StateFlow<Boolean> = tally.asStateFlow()

    override fun setTallyOn(on: Boolean) {
        preferences.edit { putBoolean(TALLY_ON, on) }
        tally.value = on
    }

    override fun tallyReadUntil(): Instant? =
        preferences.getLong(TALLY_READ_UNTIL, -1L).takeIf { it >= 0 }?.let(Instant::ofEpochMilli)

    override fun setTallyReadUntil(instant: Instant?) {
        preferences.edit { if (instant == null) remove(TALLY_READ_UNTIL) else putLong(TALLY_READ_UNTIL, instant.toEpochMilli()) }
    }

    private val checkedAt = MutableStateFlow(
        preferences.getLong(UPDATES_CHECKED_AT, -1L).takeIf { it >= 0 }?.let(Instant::ofEpochMilli),
    )
    override val updatesCheckedAt: StateFlow<Instant?> = checkedAt.asStateFlow()

    override fun updateFound(): String? = preferences.getString(UPDATE_FOUND, null)

    override fun setUpdateCheck(checkedAt: Instant, found: String?) {
        preferences.edit {
            putLong(UPDATES_CHECKED_AT, checkedAt.toEpochMilli())
            if (found == null) remove(UPDATE_FOUND) else putString(UPDATE_FOUND, found)
        }
        this.checkedAt.value = checkedAt
    }

    override fun updateNotified(): String? = preferences.getString(UPDATE_NOTIFIED, null)

    override fun setUpdateNotified(version: String?) {
        preferences.edit { if (version == null) remove(UPDATE_NOTIFIED) else putString(UPDATE_NOTIFIED, version) }
    }

    override fun updatePostponed(): UpdatePostponement? {
        val version = preferences.getString(UPDATE_POSTPONED, null) ?: return null
        val until = preferences.getLong(UPDATE_POSTPONED_UNTIL, -1L).takeIf { it >= 0 } ?: return null
        return UpdatePostponement(version, Instant.ofEpochMilli(until))
    }

    override fun setUpdatePostponed(postponement: UpdatePostponement?) {
        preferences.edit {
            if (postponement == null) {
                remove(UPDATE_POSTPONED)
                remove(UPDATE_POSTPONED_UNTIL)
            } else {
                putString(UPDATE_POSTPONED, postponement.version)
                putLong(UPDATE_POSTPONED_UNTIL, postponement.until.toEpochMilli())
            }
        }
    }

    override fun backendOverride(): BackendEnvironment? {
        val url = preferences.getString(BACKEND_URL, null) ?: return null
        val key = preferences.getString(BACKEND_KEY, null) ?: return null
        return BackendEnvironment(url, key).takeIf { it.isConfigured }
    }

    override fun setBackendOverride(environment: BackendEnvironment?) {
        preferences.edit(commit = true) {
            if (environment == null) {
                remove(BACKEND_URL)
                remove(BACKEND_KEY)
            } else {
                putString(BACKEND_URL, environment.url.trim())
                putString(BACKEND_KEY, environment.publishableKey.trim())
            }
        }
    }

    override fun devSignIn(): Boolean = preferences.getBoolean(DEV_SIGN_IN, false)

    // Committed at once, since the app restarts right after.
    override fun setDevSignIn(on: Boolean) {
        preferences.edit(commit = true) { putBoolean(DEV_SIGN_IN, on) }
    }

    private fun readPins(): List<String> =
        PlaceRules.stored(preferences.getString(PINS, null)?.split(',')?.filter { it.isNotBlank() }, DeviceKind.PHONE)

    // Nothing stored yet folds Done and Dropped away; an empty string stored means every column is open.
    private fun readCollapsedColumns(): Set<String> =
        preferences.getString(COLLAPSED_COLUMNS, null)
            ?.split(',')
            ?.filterTo(LinkedHashSet()) { it in ProjectRules.BOARD_COLUMNS }
            ?: setOf(ProjectRules.DONE, ProjectRules.DROPPED)

    private fun readQuietHours(): QuietHours {
        val start = preferences.getInt(QUIET_START, 0)
        val end = preferences.getInt(QUIET_END, 0)
        return QuietHours(LocalTime.ofSecondOfDay(start.toLong()), LocalTime.ofSecondOfDay(end.toLong()))
    }

    private fun readReviewTime(key: String): LocalTime? {
        if (!preferences.contains(key)) return ReviewReminder.DEFAULT_TIME
        val seconds = preferences.getInt(key, OFF)
        return if (seconds in 0 until SECONDS_PER_DAY) LocalTime.ofSecondOfDay(seconds.toLong()) else null
    }

    private fun readPlanTomorrow(): LocalTime? {
        if (!preferences.contains(PLAN_TOMORROW_AT)) return RitualReminder.DEFAULT_TIME
        val seconds = preferences.getInt(PLAN_TOMORROW_AT, OFF)
        return if (seconds in 0 until SECONDS_PER_DAY) LocalTime.ofSecondOfDay(seconds.toLong()) else null
    }

    private fun readAppearance() = Appearance(
        themeId = preferences.getString(THEME, null),
        mode = enumOrDefault(preferences.getString(THEME_MODE, null), Appearance.DEFAULT.mode),
        pureBlack = preferences.getBoolean(PURE_BLACK, Appearance.DEFAULT.pureBlack),
        reduceMotion = enumOrDefault(preferences.getString(REDUCE_MOTION, null), Appearance.DEFAULT.reduceMotion),
        completionSound = preferences.getBoolean(COMPLETION_SOUND, Appearance.DEFAULT.completionSound),
        compactHabits = preferences.getBoolean(COMPACT_HABITS, Appearance.DEFAULT.compactHabits),
    )

    private companion object {
        const val THEME = "theme"
        const val THEME_MODE = "theme_mode"
        const val PURE_BLACK = "pure_black"
        const val REDUCE_MOTION = "reduce_motion"
        const val COMPLETION_SOUND = "completion_sound"
        const val COMPACT_HABITS = "compact_habits"
        const val DAY_START_HOUR = "day_start_hour"
        const val DIAL_WAKE = "dial_wake"
        const val DIAL_BED = "dial_bed"
        const val DIAL_SNAP = "dial_snap"
        const val DIAL_MAKE_ROOM = "dial_make_room"
        const val QUIET_START = "quiet_hours_start"
        const val QUIET_END = "quiet_hours_end"
        const val REMINDED_UNTIL = "reminded_until"
        const val TALLY_DEVICE = "tally_device"
        const val TALLY_ON = "tally_on"
        const val TALLY_READ_UNTIL = "tally_read_until"
        const val APP_LOCK = "app_lock"
        const val PINS = "pinned_places"
        const val BOARD_VIEW = "board_view"
        const val COLLAPSED_COLUMNS = "board_collapsed_columns"
        const val GOALS_VIEW = "goals_view"
        const val PICKED_DAYS_ADD = "calendar_picked_days_add"
        const val COMPOSER_MODE = "composer_mode"
        const val NEW_YEAR_DISMISSED = "new_year_dismissed"
        const val PLAN_TOMORROW_AT = "plan_tomorrow_reminder"
        const val WEEKLY_REVIEW_AT = "weekly_review_reminder"
        const val WEEKLY_REVIEW_DAY = "weekly_review_weekday"
        const val MONTHLY_REVIEW_AT = "monthly_review_reminder"
        const val WANTS_READY_AT = "wants_ready_reminder"
        const val WHY_REMINDER = "why_reminder"
        const val OFF = -1
        const val SECONDS_PER_DAY = 86_400
        const val BACKEND_URL = "dev_backend_url"
        const val BACKEND_KEY = "dev_backend_key"
        const val DEV_SIGN_IN = "dev_sign_in"
        const val UPDATES_CHECKED_AT = "updates_checked_at"
        const val UPDATE_FOUND = "update_found"
        const val UPDATE_NOTIFIED = "update_notified"
        const val UPDATE_POSTPONED = "update_postponed"
        const val UPDATE_POSTPONED_UNTIL = "update_postponed_until"

        inline fun <reified T : Enum<T>> enumOrDefault(stored: String?, default: T): T =
            enumValues<T>().firstOrNull { it.name == stored } ?: default
    }
}
