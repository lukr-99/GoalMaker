package com.goalmaker.app.composition

import android.content.Context
import android.content.Intent
import android.util.Log
import androidx.lifecycle.DefaultLifecycleObserver
import androidx.lifecycle.LifecycleOwner
import androidx.lifecycle.ProcessLifecycleOwner
import androidx.sqlite.driver.bundled.BundledSQLiteDriver
import com.goalmaker.app.BuildConfig
import com.goalmaker.app.application.dial.DialActions
import com.goalmaker.app.application.about.AppInfo
import com.goalmaker.app.application.assistant.AssistantClient
import com.goalmaker.app.application.auth.AppLock
import com.goalmaker.app.application.auth.AuthGateway
import com.goalmaker.app.application.backup.BackupService
import com.goalmaker.app.application.activity.ActivityLog
import com.goalmaker.app.application.auth.AuthSession
import com.goalmaker.app.application.connector.ConnectorLinks
import com.goalmaker.app.application.auth.PcSignInApprovals
import com.goalmaker.app.application.auth.DevSignIn
import com.goalmaker.app.application.environment.BackendEnvironment
import com.goalmaker.app.application.problems.ProblemLog
import com.goalmaker.app.application.planning.AreaList
import com.goalmaker.app.application.planning.GoalList
import com.goalmaker.app.application.planning.HabitList
import com.goalmaker.app.application.planning.ProjectList
import com.goalmaker.app.application.planning.ReminderLook
import com.goalmaker.app.application.planning.ReviewList
import com.goalmaker.app.application.planning.ReviewRules
import com.goalmaker.app.application.planning.TallyDefaults
import com.goalmaker.app.application.planning.TallyList
import com.goalmaker.app.application.planning.TallyTracker
import com.goalmaker.app.application.planning.EventList
import com.goalmaker.app.application.planning.LifeGoalList
import com.goalmaker.app.application.planning.LifeGoalPictures
import com.goalmaker.app.application.planning.LifeGoalRules
import com.goalmaker.app.application.planning.QuoteList
import com.goalmaker.app.application.motivation.MotivationQuotes
import com.goalmaker.app.application.planning.WantList
import com.goalmaker.app.application.planning.NewRows
import com.goalmaker.app.application.planning.ReminderList
import com.goalmaker.app.application.planning.ReminderService
import com.goalmaker.app.application.planning.RitualRunList
import com.goalmaker.app.application.planning.StepList
import com.goalmaker.app.application.planning.TagList
import com.goalmaker.app.application.planning.TaskList
import com.goalmaker.app.application.settings.ProfileSettings
import com.goalmaker.app.application.settings.SettingsStore
import com.goalmaker.app.application.sync.AccountSync
import com.goalmaker.app.application.sync.ReplicaOpening
import com.goalmaker.app.application.sync.ReplicaStartup
import com.goalmaker.app.application.sync.SyncCoordinator
import com.goalmaker.app.application.sync.RemoteRejectedException
import com.goalmaker.app.application.sync.RemoteTables
import com.goalmaker.app.application.sync.RemoteUnavailableException
import com.goalmaker.app.application.sync.SyncEngine
import com.goalmaker.app.application.sync.SyncState
import com.goalmaker.app.application.update.AutoUpdateCheck
import com.goalmaker.app.application.update.PrefetchResult
import com.goalmaker.app.application.update.UpdateAlerts
import com.goalmaker.app.application.update.UpdateRequest
import com.goalmaker.app.application.update.ReleaseVerifier
import com.goalmaker.app.application.update.SignatureVerifier
import com.goalmaker.app.application.update.UpdateCheckResult
import com.goalmaker.app.application.update.UpdateService
import com.goalmaker.app.data.activity.PostgrestActivityLog
import com.goalmaker.app.data.assistant.SupabaseAssistantClient
import com.goalmaker.app.data.auth.DeviceUnlock
import com.goalmaker.app.data.auth.LocalMailbox
import com.goalmaker.app.data.auth.LocalOnlyAuthGateway
import com.goalmaker.app.domain.problems.ProblemRules
import com.goalmaker.app.data.auth.SupabaseAuthGateway
import com.goalmaker.app.data.connector.PostgrestConnectorLinks
import com.goalmaker.app.data.auth.PostgrestPcSignInApprovals
import com.goalmaker.app.data.diagnostics.CrashLog
import com.goalmaker.app.data.planning.AlarmReminderScheduler
import com.goalmaker.app.data.planning.ReminderNotifications
import com.goalmaker.app.data.planning.UsageStatsSource
import com.goalmaker.app.data.replica.ReplicaFileName
import com.goalmaker.app.data.replica.ReplicaMigrator
import com.goalmaker.app.data.replica.SqliteReplica
import com.goalmaker.app.data.settings.PostgrestProfileSettings
import com.goalmaker.app.data.settings.SharedPreferencesSettingsStore
import com.goalmaker.app.data.supabase.PostgrestHttp
import com.goalmaker.app.data.supabase.SupabaseClientFactory
import com.goalmaker.app.data.planning.FilePictureFiles
import com.goalmaker.app.data.planning.SupabasePictureCloud
import com.goalmaker.app.data.sync.LocalOnlyRemoteTables
import com.goalmaker.app.data.sync.PostgrestRemoteTables
import com.goalmaker.app.data.sync.SupabaseChangeFeed
import com.goalmaker.app.data.sync.WorkManagerSyncScheduler
import com.goalmaker.app.data.update.ApkInstallerLauncher
import com.goalmaker.app.data.update.EcdsaSignatureVerifier
import com.goalmaker.app.data.update.GitHubReleaseChannel
import com.goalmaker.app.data.update.UpdateFolder
import com.goalmaker.app.data.update.UpdateNotifications
import com.goalmaker.app.data.update.WorkManagerUpdateDownloads
import com.goalmaker.app.domain.design.DesignTokens
import com.goalmaker.app.ui.widget.MotivationStore
import com.goalmaker.app.ui.widget.WidgetData
import com.goalmaker.app.ui.widget.WidgetKind
import com.goalmaker.app.ui.widget.Widgets
import com.goalmaker.app.domain.design.LogoMark
import com.goalmaker.app.domain.planning.PromptLibrary
import com.goalmaker.app.domain.planning.PlanningDay
import com.goalmaker.app.domain.planning.ReviewReminder
import com.goalmaker.app.domain.sync.SyncedTableCatalog
import com.goalmaker.app.domain.update.ReleaseChannelAddress
import com.goalmaker.app.domain.update.ReleasePlatform
import io.github.jan.supabase.auth.auth
import io.ktor.client.HttpClient
import io.ktor.client.engine.okhttp.OkHttp
import io.ktor.client.plugins.HttpTimeout
import java.io.File
import java.time.Instant
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.ZoneId
import kotlin.system.exitProcess
import kotlin.time.Duration.Companion.seconds
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.drop
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/**
 * The one composition root: every adapter is created here and handed to the code that needs it
 * through constructors (CodePrint architecture rule). Lives as long as the process.
 */
class AppGraph(context: Context) {
    private val appContext = context.applicationContext
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.Default)

    /** Where replica and other disk work runs. */
    val io: CoroutineDispatcher = Dispatchers.IO

    val settings: SettingsStore = SharedPreferencesSettingsStore(
        appContext.getSharedPreferences("goalmaker_settings", Context.MODE_PRIVATE),
    )

    /** The themes, area colors, spacing and motion (ADR 0008), read once from the packaged tokens. */
    val design: DesignTokens = DesignTokens.parse(
        appContext.assets.open("themes.json").use { it.readBytes().toString(Charsets.UTF_8) },
    )

    /** The mark's shape, drawn in each theme's logo colors. */
    val logo: LogoMark = LogoMark.parse(appContext.assets.open("logo.json").use { it.readBytes().toString(Charsets.UTF_8) })

    /** The review prompts the app ships (docs/reviews.md). */
    val prompts: PromptLibrary = PromptLibrary.load(appContext.assets.open("prompts.json"))

    /** The Tally categories and rules the app ships (docs/tally.md). */
    val tallyDefaults: TallyDefaults = TallyDefaults.load(appContext.assets.open("tally-rules.json"))

    // A dev build skips sign-in and keeps its rows on the phone unless Settings → Developer turns
    // signing in back on; a release build always signs in and syncs (docs/sign-in.md).
    private val localOnly = BuildConfig.IS_DEV_BUILD && !settings.devSignIn()

    private val defaultBackend = BackendEnvironment(BuildConfig.DEFAULT_SUPABASE_URL, BuildConfig.DEFAULT_SUPABASE_KEY)
    private val backend = (if (BuildConfig.IS_DEV_BUILD) settings.backendOverride() else null) ?: defaultBackend
    private val supabase = SupabaseClientFactory.create(backend)

    val appInfo = AppInfo(
        versionName = BuildConfig.VERSION_NAME,
        isDevBuild = BuildConfig.IS_DEV_BUILD,
        backend = backend,
        defaultBackend = defaultBackend,
        localOnly = localOnly,
    )

    private val supabaseAuth = if (localOnly) null else SupabaseAuthGateway(supabase, scope)
    val auth: AuthGateway = supabaseAuth ?: LocalOnlyAuthGateway()

    /** The optional lock in front of the signed-in app on this phone (docs/sign-in.md). */
    val appLock = AppLock(enabled = { settings.appLock.value }, now = Instant::now)

    /** The phone's own prompt, which is what takes the lock down. */
    val deviceUnlock = DeviceUnlock(appContext)

    private val manifestKey = BuildConfig.RELEASE_MANIFEST_PUBLIC_KEY
    private val signatureVerifier: SignatureVerifier =
        if (manifestKey.isBlank()) SignatureVerifier { _, _ -> false } else EcdsaSignatureVerifier(manifestKey)

    /** Where updates come from (ADR 0010); null when this build has no channel. */
    val releaseChannel: ReleaseChannelAddress? =
        BuildConfig.UPDATE_URL.takeIf(String::isNotBlank)?.let(::ReleaseChannelAddress)

    // Its own client: an APK can take longer than any one request should, so only stalls time out.
    private val updateHttp = HttpClient(OkHttp) {
        install(HttpTimeout) {
            connectTimeoutMillis = 15_000
            socketTimeoutMillis = 60_000
        }
    }

    // App-private: the cache folder the `updates` FileProvider shares with the package installer.
    private val updateDirectory = File(appContext.cacheDir, "updates")
    private val updateFolder = UpdateFolder(updateDirectory)

    val updates = UpdateService(
        installedVersion = BuildConfig.VERSION_NAME,
        platform = ReleasePlatform.ANDROID,
        channelConfigured = manifestKey.isNotBlank() && releaseChannel != null,
        channel = GitHubReleaseChannel(
            http = updateHttp,
            address = releaseChannel ?: ReleaseChannelAddress(""),
            updatesDirectory = updateDirectory,
        ),
        verifier = ReleaseVerifier(signatureVerifier),
        installer = ApkInstallerLauncher(appContext),
        files = updateFolder,
    )

    private val updateNotifications = UpdateNotifications(appContext)

    /**
     * A found update on this phone: the notification once per version, the APK fetched ahead on an
     * unmetered network, and Later. A dev build or one without a channel does nothing.
     */
    val updateAlerts = UpdateAlerts(
        installedVersion = BuildConfig.VERSION_NAME,
        enabled = updates.canCheck,
        waiting = updates.waiting,
        memory = settings,
        notifier = updateNotifications,
        downloads = WorkManagerUpdateDownloads(appContext),
        files = updateFolder,
        now = Instant::now,
    )

    /**
     * The quiet check (docs/setup/signing-and-releases.md): a few seconds after the app comes to the
     * front, at most once a day. It never installs, and a failure is only logged.
     */
    val updateChecks = AutoUpdateCheck(updates, settings, Instant::now, afterCheck = updateAlerts::afterCheck)

    private val updateRequest = MutableStateFlow<UpdateRequest?>(null)

    /** What the update notification asked for, until Settings has shown it. */
    val updateRequested: StateFlow<UpdateRequest?> = updateRequest.asStateFlow()

    // Sync (docs/sync.md, ADR 0007). The replica opens on first use, off the main thread.
    private val catalog = SyncedTableCatalog.parse(
        appContext.assets.open("synced-tables.json").use { it.readBytes().toString(Charsets.UTF_8) },
    )
    private val replica = SqliteReplica(
        driver = BundledSQLiteDriver(),
        path = appContext.getDatabasePath(if (localOnly) LOCAL_REPLICA else ReplicaFileName.forBackend(backend.url)).path,
        catalog = catalog,
        migrations = { ReplicaMigrator.builtIn(appContext.assets) },
    )

    // Opened once at start; a file that will not open is written down and shown, not a crash (M6-06).
    private val replicaStartup = ReplicaStartup(replica) { CrashLog.write(appContext.filesDir, it) }

    /** Whether the replica opened; the app shows nothing that reads it before it has. */
    val replicaOpening: StateFlow<ReplicaOpening> = replicaStartup.state
    private val http = HttpClient(OkHttp) {
        install(HttpTimeout) {
            connectTimeoutMillis = 15_000
            requestTimeoutMillis = 30_000
        }
    }
    /**
     * A dev build against the local stack reads the sign-in code the stack caught, so a reset does
     * not cost six digits of typing (docs/sign-in.md). Null on any other build or backend.
     */
    val devCode: (suspend (String) -> String?)? =
        (if (BuildConfig.IS_DEV_BUILD) DevSignIn.mailboxOf(backend.url) else null)
            ?.let { mailbox -> LocalMailbox(http, mailbox)::codeFor }

    // A token the server turns away gets a refresh; turned away again, the session ends (docs/sign-in.md).
    private val postgrest = PostgrestHttp(
        http = http,
        baseUrl = backend.url,
        publishableKey = backend.publishableKey,
        refreshSession = { supabaseAuth?.refresh() ?: false },
        endSession = { supabaseAuth?.endSession() },
    ) {
        supabase.auth.currentAccessTokenOrNull()
    }
    private val remote: RemoteTables = if (localOnly) LocalOnlyRemoteTables(Instant::now) else PostgrestRemoteTables(postgrest)

    /** The Claude connector's links (docs/connector.md), read and changed online. */
    val connectorLinks: ConnectorLinks = PostgrestConnectorLinks(postgrest)

    /** The phone's answer to a PC's QR sign-in (ADR 0020). */
    val pcSignInApprovals: PcSignInApprovals = PostgrestPcSignInApprovals(postgrest)

    /** The server's activity log with undo (docs/activity.md), read online. */
    val activity: ActivityLog = PostgrestActivityLog(postgrest)

    /** The quick chat's server side (spec, "Quick chat (M7)"), called as the signed-in owner. */
    val assistant: AssistantClient = SupabaseAssistantClient(
        http = http,
        baseUrl = backend.url,
        publishableKey = backend.publishableKey,
        refreshSession = { supabaseAuth?.refresh() ?: false },
    ) {
        if (localOnly) null else supabase.auth.currentAccessTokenOrNull()
    }

    /** Who the chat runs as: nobody in a dev build that keeps everything on the phone, which has no server. */
    val chatSession: StateFlow<AuthSession> = if (localOnly) MutableStateFlow(AuthSession.SignedOut) else auth.session

    // The profile keeps the device's time zone and day start, so the connector's "today" agrees.
    private val profile: ProfileSettings = PostgrestProfileSettings(postgrest) {
        (auth.session.value as? AuthSession.SignedIn)?.userId?.takeIf(String::isNotBlank)
    }

    val sync = SyncCoordinator(
        engine = SyncEngine(catalog, replica, remote, pulls = !localOnly, now = Instant::now),
        replica = replica,
        scope = scope,
        io = io,
        now = Instant::now,
        debounce = 2.seconds,
    )

    private val accountSync = AccountSync(catalog, replica, sync, io)

    private val newRows = NewRows(
        catalog = catalog,
        ownerId = { (auth.session.value as? AuthSession.SignedIn)?.userId?.takeIf(String::isNotBlank) },
        now = Instant::now,
    )
    val areas = AreaList(replica, newRows, design.areaColors.map { it.id }, sync::request)
    val tags = TagList(replica, newRows, sync::request)
    val steps = StepList(replica, newRows, sync::request)
    val goals = GoalList(replica, newRows, sync::request)
    val habits = HabitList(replica, newRows, sync::request)
    val reviews = ReviewList(replica, newRows, sync::request)
    val wants = WantList(replica, newRows, sync::request, ::today)
    val tally = TallyList(replica, newRows, sync::request, settings::tallyDevice)

    /** Tally on this phone (docs/tally.md): counts nothing until the owner turns it on and grants usage access. */
    val tallyTracker = TallyTracker(
        usage = UsageStatsSource(appContext),
        tally = tally,
        defaults = tallyDefaults.rules,
        settings = settings,
        now = Instant::now,
        zone = ZoneId::systemDefault,
    )
    val projects = ProjectList(replica, newRows, sync::request)

    /** Life goals and their pictures' rows (docs/life-goals.md). */
    val lifeGoals = LifeGoalList(replica, newRows, sync::request)

    /** Calendar events: trips, holidays and the like that take up days (docs/calendar.md, ADR 0019). */
    val events = EventList(replica, newRows, sync::request)

    /** Quotes the owner keeps to motivate themselves (docs/quotes.md). */
    val quotes = QuoteList(replica, newRows, sync::request)

    /** The Motivation widgets' words as quotes: the one-time copy and the configure screen's new words. */
    val motivationQuotes = MotivationQuotes(quotes, MotivationStore.of(appContext)) { newRows.owner() != null }

    /**
     * Life goal picture files (ADR 0018): kept in private app storage, sent to the owner's folder in
     * the bucket and brought down once. A dev build that keeps everything on the phone keeps them here.
     */
    val lifeGoalPictures = LifeGoalPictures(
        lifeGoals = lifeGoals,
        files = FilePictureFiles(File(appContext.filesDir, "life-goal-pictures")),
        cloud = SupabasePictureCloud(
            http = http,
            baseUrl = backend.url,
            publishableKey = backend.publishableKey,
            refreshSession = { supabaseAuth?.refresh() ?: false },
        ) { supabase.auth.currentAccessTokenOrNull() },
        owner = { if (localOnly) null else newRows.owner() },
        now = Instant::now,
        requestTransfer = ::transferPictures,
    )

    val tasks = TaskList(replica, newRows, areas, tags, projects, sync::request, ::today)
    val dial = DialActions(tasks, habits, { settings.dayStartHour.value }, { settings.dial.value.wake })

    /** Reading the owner's data out to a file and back in (docs/backup.md). */
    val backup = BackupService(
        catalog = catalog,
        replica = replica,
        ownerId = { (auth.session.value as? AuthSession.SignedIn)?.userId },
        appVersion = appInfo.versionName,
        app = "android",
        now = Instant::now,
    )

    /** The planning day it is now, by the owner's day start (docs/lists.md). */
    fun today(): LocalDate = PlanningDay.of(LocalDateTime.now(), settings.dayStartHour.value)

    // Reminders (docs/reminders.md): the replica decides, AlarmManager carries the one armed alarm.
    val reminderNotifications = ReminderNotifications(appContext)
    /** The reminder rows themselves; the calendar reads them, the service arms them. */
    val reminderList = ReminderList(replica, newRows, sync::request)
    /** Which rituals ran on which planning day (docs/reminders.md, docs/reviews.md). */
    val rituals = RitualRunList(replica, newRows, sync::request)
    val reminders = ReminderService(
        reminders = reminderList,
        tasks = tasks,
        scheduler = AlarmReminderScheduler(appContext),
        quietHours = { settings.quietHours.value },
        dayStartHour = { settings.dayStartHour.value },
        now = LocalDateTime::now,
        remindedUntil = { settings.remindedUntil()?.atZone(ZoneId.systemDefault())?.toLocalDateTime() },
        setRemindedUntil = { settings.setRemindedUntil(it.atZone(ZoneId.systemDefault()).toInstant()) },
        rituals = rituals,
        planTomorrowAt = { settings.planTomorrowReminder.value },
        weeklyReviewAt = { settings.weeklyReviewReminder.value },
        weeklyReviewWeekday = { settings.weeklyReviewWeekday.value },
        monthlyReviewAt = { settings.monthlyReviewReminder.value },
        wants = wants,
        wantsReadyAt = { settings.wantsReadyReminder.value },
        habits = habits,
        lifeGoals = lifeGoals,
        whyFrequency = { settings.whyReminder.value },
    )

    private val planRequest = MutableStateFlow(false)

    /** True while the Plan tomorrow reminder asked for the ritual and it isn't on screen yet. */
    val planRequested: StateFlow<Boolean> = planRequest.asStateFlow()

    private val wantsRequest = MutableStateFlow(false)

    /** True while the wants notification asked for the Wants place and it isn't on screen yet. */
    val wantsRequested: StateFlow<Boolean> = wantsRequest.asStateFlow()

    private val habitsRequest = MutableStateFlow(false)

    /** True while a habit reminder asked for the Habits place and it isn't on screen yet. */
    val habitsRequested: StateFlow<Boolean> = habitsRequest.asStateFlow()

    private val habitLogRequest = MutableStateFlow<String?>(null)

    /** The habit whose log dialog a habit reminder's Log asked for, until the Habits place opens it. */
    val habitLogRequested: StateFlow<String?> = habitLogRequest.asStateFlow()

    private val lifeGoalRequest = MutableStateFlow<String?>(null)

    /** The life goal the why reminder asked for, until the Life goals place has shown it. */
    val lifeGoalRequested: StateFlow<String?> = lifeGoalRequest.asStateFlow()

    private val goalsRequest = MutableStateFlow(false)

    /** True while a home screen widget asked for the Goals place and it isn't on screen yet (docs/widgets.md). */
    val goalsRequested: StateFlow<Boolean> = goalsRequest.asStateFlow()

    private val reviewRequest = MutableStateFlow<Pair<String, LocalDate>?>(null)

    /** The review a reminder asked for (its kind and period), until it is on screen (docs/reviews.md). */
    val reviewRequested: StateFlow<Pair<String, LocalDate>?> = reviewRequest.asStateFlow()

    private val changeFeed = SupabaseChangeFeed(supabase, catalog, scope, sync::request)
    private val backgroundSync = WorkManagerSyncScheduler(appContext)

    @Volatile private var signedIn = false

    @Volatile private var visible = false

    /** What went wrong while nobody was watching (docs/problems.md). */
    val problems = ProblemLog()

    init {
        reminderNotifications.createChannels()
        if (updates.canCheck) {
            updateNotifications.createChannel()
            // An update installed since the last start takes its notification and file with it.
            scope.launch(io) { updateAlerts.settle() }
        }
        // What would not sync belongs in Settings, where it can be read and acted on, rather than in
        // the top bar of a list (docs/problems.md). A run that comes right clears it again.
        scope.launch {
            sync.status.collect { status ->
                when (status.state) {
                    SyncState.NEEDS_ATTENTION -> problems.report(ProblemRules.SYNC, status.problem)
                    SyncState.IDLE -> problems.clear(ProblemRules.SYNC)
                    else -> Unit
                }
            }
        }
        // Nothing reads the replica until it has opened; one that will not open stays shut (M6-06).
        scope.launch(io) {
            if (replicaStartup.open() == ReplicaOpening.Open) followTheReplica()
        }
        sync.afterRun = { report ->
            if (report.pulled > 0) tasks.repairSeries()
            if (report.pulled > 0 || report.pushed > 0) {
                reminders.rearm()
                reminders.stale(reminderNotifications.shown()).forEach(reminderNotifications::clear)
                reminderNotifications.shownPlanTomorrow()
                    .filter(reminders::planTomorrowStale)
                    .forEach(reminderNotifications::clearPlanTomorrow)
                reminderNotifications.shownReviews()
                    .filter { (ritual, day) -> reminders.reviewStale(ritual, day) }
                    .forEach { (ritual, day) -> reminderNotifications.clearReview(ritual, day) }
                clearStaleWants()
                clearStaleWhy()
                transferPictures()
                reminderNotifications.shownHabits()
                    .filter { (habitId, day) -> reminders.habitStale(habitId, day) }
                    .forEach { (habitId, day) -> reminderNotifications.clearHabit(habitId, day) }
            }
        }
        scope.launch {
            settings.dayStartHour.drop(1).collect { if (signedIn) updateProfile() }
        }
        scope.launch {
            sync.status.collect { status ->
                if (status.state == SyncState.OFFLINE && status.pendingChanges > 0) backgroundSync.syncWhenOnline()
            }
        }
        // Realtime only while the app is on screen; WorkManager covers the rest.
        ProcessLifecycleOwner.get().lifecycle.addObserver(
            object : DefaultLifecycleObserver {
                override fun onStart(owner: LifecycleOwner) {
                    visible = true
                    appLock.cameBack()
                    if (updates.canCheck) {
                        scope.launch {
                            val result = updateChecks.afterStart()
                            if (result is UpdateCheckResult.Failed) Log.i(LOG_TAG, "The update check failed: ${result.detail}")
                        }
                    }
                    if (signedIn) {
                        if (!localOnly) changeFeed.start()
                        scope.launch(io) { if (replicaOpened()) tallyTracker.track() }
                        sync.request()
                    }
                }

                override fun onStop(owner: LifecycleOwner) {
                    visible = false
                    // The lock goes up as the app leaves rather than when it comes back, so the
                    // day is not left on show behind it (docs/sign-in.md).
                    appLock.leftTheScreen()
                    changeFeed.stop()
                }
            },
        )
    }

    // What watches the replica, started once it is open.
    private fun followTheReplica() {
        // A sync can leave a series with two open occurrences; every device settles it the same way.
        // A sync can also change when the next reminder is due, and settle reminders on screen here
        // that were handled on the other device, so the alarm is redone and stale ones come down.
        // A want added, decided or deleted here moves the next alarm and may settle the notification.
        scope.launch(io) {
            wants.watch().collect {
                reminders.rearm()
                clearStaleWants()
            }
        }
        // A life goal added, closed or deleted changes whether the why reminder waits, and may settle it.
        scope.launch(io) {
            lifeGoals.watch().drop(1).collect {
                reminders.rearm()
                clearStaleWhy()
            }
        }
        // The home screen widgets show the replica, so a change made in the app or brought in by a
        // sync draws them again, a moment after the last of a burst (docs/widgets.md).
        scope.launch(io) {
            combine(WidgetData.TABLES.map(replica::watch)) { versions -> versions.toList() }
                .drop(1)
                .collectLatest {
                    delay(WIDGET_REDRAW_DELAY)
                    Widgets.refresh(appContext)
                }
        }
        scope.launch {
            settings.appearance.drop(1).collectLatest { Widgets.refresh(appContext) }
        }
        // A life goal picture that came down draws the Life goals widget again.
        scope.launch(io) {
            lifeGoalPictures.changes.drop(1).collectLatest {
                delay(WIDGET_REDRAW_DELAY)
                Widgets.redraw(appContext, WidgetKind.LIFE_GOALS)
            }
        }
        scope.launch {
            auth.session.collect { session ->
                when (session) {
                    is AuthSession.SignedIn -> onSignedIn(session)
                    AuthSession.SignedOut -> onSignedOut()
                    AuthSession.Loading -> Unit
                }
            }
        }
    }

    /** True once the replica is open; false when it would not open, and nothing should read it. */
    suspend fun replicaOpened(): Boolean = replicaOpening.first { it != ReplicaOpening.Opening } == ReplicaOpening.Open

    /** Nobody is signed in, yet the replica still holds the owner's rows: the session ended. */
    suspend fun sessionEnded(): Boolean = accountSync.sessionEnded()

    /**
     * One sync for WorkManager. True when done (or nobody is signed in, or the replica would not
     * open), false when the server couldn't be reached and the run should be retried.
     */
    suspend fun syncInBackground(): Boolean {
        if (!replicaOpened()) return true
        val session = auth.session.first { it != AuthSession.Loading } as? AuthSession.SignedIn ?: return true
        // The worker can come before the sign-in is handled; someone else's rows never go up.
        accountSync.prepare(session.userId)
        // Tally's totals go out with this push (docs/tally.md).
        withContext(io) { tallyTracker.track() }
        val reached = !sync.syncNow().offline
        // Pictures go up and come down after the rows they belong to (ADR 0018).
        lifeGoalPictures.transfer()
        // What came in may change what the home screen shows (docs/widgets.md).
        Widgets.refresh(appContext)
        return reached
    }

    /** Relaunches the app so a changed backend takes effect (dev builds only). */
    val restartApp: () -> Unit = {
        appContext.packageManager.getLaunchIntentForPackage(appContext.packageName)?.let { launch ->
            appContext.startActivity(Intent.makeRestartActivityTask(launch.component))
        }
        exitProcess(0)
    }

    /**
     * The background download (WorkManager): fetches the waiting update's APK and checks it against
     * the signed manifest. In a process the check has not run in yet, it checks first. Null when
     * there is nothing to fetch.
     */
    suspend fun prefetchUpdate(): PrefetchResult? {
        if (!updates.canCheck) return null
        return when (val found = updates.waiting.value ?: updateChecks.checkNow()) {
            is UpdateCheckResult.Available -> updates.prefetch(found)
            is UpdateCheckResult.Failed -> PrefetchResult.Failed(found.detail)
            else -> null
        }
    }

    /** The owner tapped the update notification, or its Install: Settings opens at the update. */
    fun openedForUpdate(install: Boolean) {
        updateRequest.value = if (install) UpdateRequest.INSTALL else UpdateRequest.SHOW
    }

    /** Settings has shown the update, so the request is settled. */
    fun updateRequestHandled() {
        updateRequest.value = null
    }

    /** The owner opened the app from a reminder's notification, which settles it as dismissed. */
    fun openedFromReminder(reminderId: String) {
        scope.launch(io) { reminders.dismiss(reminderId) }
    }

    /**
     * The owner opened the app from the Plan tomorrow reminder, so the ritual opens and the reminder
     * goes (Android only takes a notification down by itself when its body is tapped, not a button).
     */
    fun openedForPlan() {
        planRequest.value = true
        reminderNotifications.shownPlanTomorrow().forEach(reminderNotifications::clearPlanTomorrow)
    }

    /** The ritual is on screen, so the request is settled. */
    fun planOpened() {
        planRequest.value = false
    }

    // One picture transfer at a time, off the main thread; LifeGoalPictures waits for a running one.
    private fun transferPictures() {
        scope.launch(io) { if (replicaOpened()) lifeGoalPictures.transfer() }
    }

    /** The owner opened the app from the wants notification: the Wants place opens. */
    fun openedForWants() {
        wantsRequest.value = true
    }

    // A wants notification goes once every want it names was decided, here or on the other device.
    private fun clearStaleWants() {
        reminderNotifications.shownWants()
            .filter { (_, ids) -> reminders.wantsStale(ids) }
            .forEach { (day, _) -> reminderNotifications.clearWants(day) }
    }

    /** The owner opened the app from the why reminder: the Life goals place opens on that life goal. */
    fun openedForLifeGoal(lifeGoalId: String) {
        lifeGoalRequest.value = lifeGoalId
    }

    /** The Life goals place showed the life goal, so the request is settled. */
    fun lifeGoalOpened() {
        lifeGoalRequest.value = null
    }

    // A why reminder goes once its life goal is no longer open, here or on the other device.
    private fun clearStaleWhy() {
        reminderNotifications.shownWhy().filter(reminders::whyStale).forEach(reminderNotifications::clearWhy)
    }

    /** The Wants place is on screen, so the request is settled. */
    fun wantsOpened() {
        wantsRequest.value = false
    }

    /** The owner tapped the Goals or Motivation widget: the Goals place opens. */
    fun openedForGoals() {
        goalsRequest.value = true
    }

    /**
     * The owner opened the app from a habit reminder: the Habits place opens, on the habit's log dialog
     * when that was its Log, and the reminder goes (a button that opens the app doesn't take it down).
     */
    fun openedForHabits(habitId: String?, day: LocalDate?, log: Boolean) {
        if (log) habitLogRequest.value = habitId
        habitsRequest.value = true
        if (habitId != null && day != null) reminderNotifications.clearHabit(habitId, day)
    }

    /** The Habits place is on screen, so the request is settled. */
    fun habitsOpened() {
        habitsRequest.value = false
    }

    /** The Habits place opened the log dialog a habit reminder asked for, or found no such habit. */
    fun habitLogOpened() {
        habitLogRequest.value = null
    }

    /** The Goals place is on screen, so the request is settled. */
    fun goalsOpened() {
        goalsRequest.value = false
    }

    /**
     * Shows everything a look found: the task reminders, the evening Plan tomorrow, the review
     * reminders, the wants that became ready and the habits still left at their reminder time. The
     * alarm and a sign-in both come through here.
     */
    fun show(look: ReminderLook) {
        look.reminders.forEach(reminderNotifications::show)
        look.planTomorrow?.let(reminderNotifications::showPlanTomorrow)
        look.weeklyReview?.let { day ->
            reminderNotifications.showReview(
                RitualRunList.WEEKLY_REVIEW,
                day,
                "weekly",
                ReviewReminder.periodStart("weekly", day),
                letter = ReviewRules.letterWaiting("weekly", day, reviews.all()),
            )
        }
        look.monthlyReview?.let { day ->
            reminderNotifications.showReview(
                RitualRunList.MONTHLY_REVIEW,
                day,
                "monthly",
                ReviewReminder.periodStart("monthly", day),
                letter = ReviewRules.letterWaiting("monthly", day, reviews.all()),
            )
        }
        look.wants?.let { due ->
            val byId = wants.all().associateBy { it.id }
            reminderNotifications.showWants(due, due.wantIds.mapNotNull { byId[it]?.title })
        }
        if (look.habits.isNotEmpty()) {
            val data = habits.read()
            look.habits.forEach { due -> reminderNotifications.showHabit(due, data.checkinsOf(due.habit.id)) }
        }
        look.why?.let { due ->
            lifeGoals.get(due.lifeGoalId)?.let { goal ->
                reminderNotifications.showWhy(
                    due = due,
                    title = goal.title,
                    why = goal.why,
                    timeLeft = LifeGoalRules.timeLeft(goal.by, today()),
                    picture = lifeGoals.pictures(goal.id).firstNotNullOfOrNull { lifeGoalPictures.read(it.id) },
                )
            }
        }
    }

    /** The owner opened the app from a review reminder: the review opens and the reminders come down. */
    fun openedForReview(kind: String, periodStart: LocalDate) {
        reviewRequest.value = kind to periodStart
        reminderNotifications.shownReviews().forEach { (ritual, day) -> reminderNotifications.clearReview(ritual, day) }
    }

    /** The review is on screen, so the request is settled. */
    fun reviewOpened() {
        reviewRequest.value = null
    }

    /** A review was written on planning [day]: its reminder stays quiet that day on every device. */
    fun reviewFinished(kind: String, day: LocalDate) {
        val ritual = if (kind == "monthly") RitualRunList.MONTHLY_REVIEW else RitualRunList.WEEKLY_REVIEW
        scope.launch(io) {
            reminders.finishReview(ritual, day)
            reminderNotifications.clearReview(ritual, day)
        }
    }

    /** The ritual ran to the end on planning [day]: its evening reminder stays quiet that day everywhere. */
    fun planTomorrowFinished(day: LocalDate) {
        scope.launch(io) {
            reminders.finishPlanTomorrow(day)
            reminderNotifications.clearPlanTomorrow(day)
        }
    }

    private suspend fun onSignedIn(session: AuthSession.SignedIn) {
        accountSync.signedIn(session.userId)
        signedIn = true
        if (!localOnly) backgroundSync.keepSyncing()
        // Anything that was due while the app was away, and the alarm for what comes next.
        withContext(io) {
            show(reminders.catchUp())
        }
        if (visible && !localOnly) changeFeed.start()
        copyMotivationWords()
        updateProfile()
    }

    /**
     * The words Motivation widgets kept before quotes become quotes (docs/quotes.md). It runs after a
     * sync has brought down the quotes already made elsewhere, so the same words are not added twice,
     * and once offline too: the words are safe in the outbox. Nothing is lost if it fails, as the
     * widgets keep their words; the next start tries again.
     */
    private fun copyMotivationWords() {
        scope.launch(io) {
            try {
                if (!motivationQuotes.needed()) return@launch
                if (!localOnly) sync.syncNow()
                if (motivationQuotes.copyOld().isNotEmpty()) Widgets.redraw(appContext, WidgetKind.MOTIVATION)
            } catch (cancelled: CancellationException) {
                throw cancelled
            } catch (error: Exception) {
                Log.w(LOG_TAG, "The Motivation widgets' words could not be copied to quotes", error)
            }
        }
    }

    // Best effort: offline, the next sign-in or day-start change writes it.
    private suspend fun updateProfile() {
        if (localOnly) return
        try {
            withContext(io) { profile.update(ZoneId.systemDefault().id, settings.dayStartHour.value) }
        } catch (_: RemoteUnavailableException) {
        } catch (_: RemoteRejectedException) {
        }
    }

    private fun onSignedOut() {
        signedIn = false
        accountSync.signedOut()
        backgroundSync.stop()
        changeFeed.stop()
        reminders.rearm()
    }

    private companion object {
        // A dev build's own replica, never mixed with one a release build synced.
        const val LOCAL_REPLICA = "replica-local.db"
        const val LOG_TAG = "GoalMaker"

        // A sync writes table by table; the widgets draw once it has settled.
        val WIDGET_REDRAW_DELAY = 1.seconds
    }
}
