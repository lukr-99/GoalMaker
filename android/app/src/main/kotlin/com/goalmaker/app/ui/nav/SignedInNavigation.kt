package com.goalmaker.app.ui.nav

import android.content.ActivityNotFoundException
import android.content.Context
import android.content.Intent
import android.provider.Settings
import androidx.compose.animation.ExperimentalSharedTransitionApi
import androidx.compose.animation.SharedTransitionLayout
import androidx.activity.compose.BackHandler
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.remember
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.platform.LocalContext
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.lifecycle.viewmodel.navigation3.rememberViewModelStoreNavEntryDecorator
import androidx.navigation3.runtime.entryProvider
import androidx.navigation3.runtime.rememberNavBackStack
import androidx.navigation3.runtime.rememberSaveableStateHolderNavEntryDecorator
import androidx.navigation3.ui.NavDisplay
import java.time.LocalDate
import java.time.LocalDateTime
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.goalmaker.app.composition.AppGraph
import com.goalmaker.app.domain.navigation.PlaceRules
import com.goalmaker.app.ui.dial.DialScreen
import com.goalmaker.app.ui.dial.DialViewModel
import com.goalmaker.app.ui.settings.SettingsPage
import com.goalmaker.app.ui.settings.SettingsScreen
import com.goalmaker.app.ui.settings.SettingsSections
import com.goalmaker.app.ui.settings.SettingsViewModel
import com.goalmaker.app.ui.about.AboutKey
import com.goalmaker.app.ui.about.AboutScreen
import com.goalmaker.app.ui.activity.ActivityKey
import com.goalmaker.app.ui.activity.ActivityScreen
import com.goalmaker.app.ui.activity.ActivityViewModel
import com.goalmaker.app.ui.archive.ArchiveKey
import com.goalmaker.app.ui.archive.ArchiveScreen
import com.goalmaker.app.ui.archive.ArchiveViewModel
import com.goalmaker.app.ui.areas.AreasKey
import com.goalmaker.app.ui.areas.AreasScreen
import com.goalmaker.app.ui.areas.AreasViewModel
import com.goalmaker.app.ui.connector.ConnectorKey
import com.goalmaker.app.ui.connector.ConnectorScreen
import com.goalmaker.app.ui.connector.ConnectorViewModel
import com.goalmaker.app.ui.pcsignin.PcSignInKey
import com.goalmaker.app.ui.pcsignin.PcSignInScreen
import com.goalmaker.app.ui.pcsignin.PcSignInViewModel
import com.goalmaker.app.ui.goals.GoalsKey
import com.goalmaker.app.ui.goals.GoalsScreen
import com.goalmaker.app.ui.goals.GoalsViewModel
import com.goalmaker.app.ui.habits.HabitsKey
import com.goalmaker.app.ui.habits.HabitsScreen
import com.goalmaker.app.ui.habits.HabitsViewModel
import com.goalmaker.app.ui.lists.ListTab
import com.goalmaker.app.ui.lists.ListsScreen
import com.goalmaker.app.ui.lists.ListsViewModel
import com.goalmaker.app.ui.places.PlacesScreen
import com.goalmaker.app.ui.places.PlacesViewModel
import com.goalmaker.app.ui.plan.PlanScreen
import com.goalmaker.app.ui.review.ReviewKey
import com.goalmaker.app.ui.review.ReviewScreen
import com.goalmaker.app.ui.review.ReviewViewModel
import com.goalmaker.app.ui.review.ReviewsKey
import com.goalmaker.app.ui.calendar.CalendarScreen
import com.goalmaker.app.ui.chat.ChatViewModel
import com.goalmaker.app.ui.calendar.CalendarViewModel
import com.goalmaker.app.ui.projects.ProjectsScreen
import com.goalmaker.app.ui.projects.ProjectsViewModel
import com.goalmaker.app.ui.stats.StatsKey
import com.goalmaker.app.ui.stats.StatsScreen
import com.goalmaker.app.ui.stats.StatsViewModel
import com.goalmaker.app.ui.review.ReviewsScreen
import com.goalmaker.app.ui.review.ReviewsViewModel
import com.goalmaker.app.ui.plan.PlanViewModel
import com.goalmaker.app.ui.tally.TallyScreen
import com.goalmaker.app.ui.tally.TallyViewModel
import com.goalmaker.app.ui.task.TaskKey
import com.goalmaker.app.ui.task.TaskScreen
import com.goalmaker.app.ui.task.TaskViewModel
import com.goalmaker.app.ui.lifegoals.LifeGoalsScreen
import com.goalmaker.app.ui.lifegoals.LifeGoalsViewModel
import com.goalmaker.app.ui.quotes.QuotesScreen
import com.goalmaker.app.ui.quotes.QuotesViewModel
import com.goalmaker.app.ui.wants.WantsScreen
import com.goalmaker.app.ui.wants.WantsViewModel
import com.goalmaker.app.ui.focus.FocusScreen
import com.goalmaker.app.ui.tasks.AllTasksScreen
import com.goalmaker.app.ui.tasks.AllTasksViewModel
import com.goalmaker.app.ui.focus.FocusViewModel
import com.goalmaker.app.ui.theme.AppTheme

/**
 * The signed-in part of the app: a Navigation 3 back stack starting at Today. Screens move as
 * [NavTransitions] says, and a task row and the task's details share their bounds.
 */
@OptIn(ExperimentalSharedTransitionApi::class)
@Composable
fun SignedInNavigation(graph: AppGraph) {
    val backStack = rememberNavBackStack(TodayKey)
    // A review goes on the stack once: a second tap while it slides in would stack it twice, and
    // its last button would then seem to do nothing, showing the same review again.
    val openReview: (String, LocalDate) -> Unit = { kind, start ->
        val key = ReviewKey(kind, start.toString())
        if (key !in backStack) backStack.add(key)
    }
    // Every place is a tab of the start screen (ADR 0014): the pinned ones in the bottom bar, and the
    // rest reached from Places. Which one is on show, and the list the lists come back to.
    val pins by graph.settings.pins.collectAsStateWithLifecycle()
    val home = if (PlaceRules.TODAY in pins) PlaceRules.TODAY else pins.first()
    var place by rememberSaveable { mutableStateOf(home) }
    var listTab by rememberSaveable { mutableStateOf(ListTab.TODAY) }
    fun select(destination: String) {
        while (backStack.size > 1) backStack.removeLastOrNull()
        place = destination
        PlaceLook.tab(destination)?.let { listTab = it }
    }
    // A place opened from Places goes back there; any other place goes back home (Today, unless it
    // was unpinned), and only home's Back leaves the app. Registered before the NavDisplay, so a
    // screen on top of the tabs always gets Back first.
    val fromHub = place != PlaceLook.HUB && place !in pins
    BackHandler(enabled = place != home && backStack.size == 1) { select(if (fromHub) PlaceLook.HUB else home) }
    val backToHub: (() -> Unit)? = if (fromHub) ({ select(PlaceLook.HUB) }) else null
    // A `/want` line opens the Wants place with its add sheet, the title filled in.
    var wantTitle by rememberSaveable { mutableStateOf<String?>(null) }
    // What went wrong while nobody was watching: the mark on the gear, and the card in Settings.
    val problems by graph.problems.problems.collectAsStateWithLifecycle()
    // An update the last check found, unless Later put it off: the accent mark on the gear.
    val updateWaiting by graph.updateAlerts.mark.collectAsStateWithLifecycle()
    // The update notification opens Settings at the update, on top of whatever was open.
    val updateRequested by graph.updateRequested.collectAsState()
    LaunchedEffect(updateRequested) {
        // It lands on the page that holds Updates, with Settings under it for Back.
        val updates = SettingsPageKey(SettingsSections.UPDATE_PAGE.id)
        if (updateRequested != null && backStack.lastOrNull() != updates) {
            if (backStack.lastOrNull() != SettingsKey) backStack.add(SettingsKey)
            backStack.add(updates)
        }
    }
    // The evening Plan tomorrow reminder opens the ritual on top of whatever was open.
    val planRequested by graph.planRequested.collectAsState()
    LaunchedEffect(planRequested) {
        if (planRequested) {
            if (backStack.lastOrNull() != PlanKey) backStack.add(PlanKey)
            graph.planOpened()
        }
    }
    // The wants notification opens the Wants place, pinned or not.
    val wantsRequested by graph.wantsRequested.collectAsState()
    LaunchedEffect(wantsRequested) {
        if (wantsRequested) {
            select(PlaceRules.WANTS)
            graph.wantsOpened()
        }
    }
    // The why reminder opens the Life goals place on its life goal, pinned or not.
    val lifeGoalRequested by graph.lifeGoalRequested.collectAsState()
    LaunchedEffect(lifeGoalRequested) {
        if (lifeGoalRequested != null) select(PlaceRules.LIFE_GOALS)
    }
    // A habit reminder opens the Habits place, pinned or not.
    val habitsRequested by graph.habitsRequested.collectAsState()
    LaunchedEffect(habitsRequested) {
        if (habitsRequested) {
            select(PlaceRules.HABITS)
            graph.habitsOpened()
        }
    }
    // The Goals and Motivation widgets open the Goals place, pinned or not.
    val goalsRequested by graph.goalsRequested.collectAsState()
    LaunchedEffect(goalsRequested) {
        if (goalsRequested) {
            select(PlaceRules.GOALS)
            graph.goalsOpened()
        }
    }
    // A review reminder opens the review it asked for, on top of whatever was open.
    val reviewRequested by graph.reviewRequested.collectAsState()
    LaunchedEffect(reviewRequested) {
        reviewRequested?.let { (kind, start) ->
            val key = ReviewKey(kind, start.toString())
            if (backStack.lastOrNull() != key) backStack.add(key)
            graph.reviewOpened()
        }
    }
    val motion = AppTheme.motion
    val reduced = AppTheme.reduceMotion
    val transitions = remember(motion, reduced) { NavTransitions(motion, reduced) }
    val context = LocalContext.current
    // One page of Settings; the main one and each page it links to share it.
    val settingsPage: @Composable (SettingsPage) -> Unit = { page ->
        val settingsViewModel = viewModel {
            SettingsViewModel(
                auth = graph.auth,
                sync = graph.sync,
                settings = graph.settings,
                reminders = graph.reminders,
                io = graph.io,
                design = graph.design,
                updates = graph.updates,
                updateChecks = graph.updateChecks,
                updateAlerts = graph.updateAlerts,
                releasesPage = graph.releaseChannel?.releasesPage,
                appInfo = graph.appInfo,
                backup = graph.backup,
                requestSync = graph.sync::request,
                restartApp = graph.restartApp,
                unlockAvailability = graph.deviceUnlock::availability,
                appLockTurned = graph.appLock::turned,
                importantDnd = graph.reminderNotifications::importantThroughDnd,
            )
        }
        // The Areas and tags section shows the areas in use and the tags, read as the manager reads them.
        val areasViewModel = viewModel { AreasViewModel(graph.areas, graph.tags, graph.projects, graph.io) }
        val areasState by areasViewModel.uiState.collectAsStateWithLifecycle()
        SettingsScreen(
            viewModel = settingsViewModel,
            page = page,
            onOpenPage = { opened -> backStack.add(SettingsPageKey(opened.id)) },
            areas = areasState.active,
            tags = areasState.tags,
            onBack = { backStack.removeLastOrNull() },
            onOpenAreas = { backStack.add(AreasKey) },
            onOpenConnector = { backStack.add(ConnectorKey) },
            onOpenPcSignIn = { backStack.add(PcSignInKey) },
            onOpenActivity = { backStack.add(ActivityKey) },
            onOpenAbout = { backStack.add(AboutKey) },
            problems = problems,
            onProblemsRead = graph.problems::read,
            updateRequest = updateRequested,
            onUpdateRequestHandled = graph::updateRequestHandled,
            onOpenDndSettings = { state -> openSystemPage(context, graph.reminderNotifications.dndSettings(state)) },
        )
    }
    // The bottom bar's quick chat (docs/composer.md). Goals and Habits opened on top of Today keep a
    // thread of their own, for as long as they are open.
    val newChat = {
        ChatViewModel(
            assistant = graph.assistant,
            settings = graph.settings,
            session = graph.chatSession,
            syncStatus = graph.sync.status,
            syncNow = { graph.sync.syncNow() },
        )
    }
    SharedTransitionLayout {
        CompositionLocalProvider(LocalSharedTransitionScope provides this) {
            NavDisplay(
                backStack = backStack,
                onBack = { backStack.removeLastOrNull() },
                entryDecorators = listOf(
                    rememberSaveableStateHolderNavEntryDecorator(),
                    rememberViewModelStoreNavEntryDecorator(),
                ),
                sharedTransitionScope = this,
                transitionSpec = { transitions.forward() },
                popTransitionSpec = { transitions.back() },
                predictivePopTransitionSpec = { transitions.backSwipe() },
                entryProvider = entryProvider {
                    entry<TodayKey> {
                        val listsViewModel = viewModel {
                            ListsViewModel(
                                tasks = graph.tasks,
                                areas = graph.areas,
                                tags = graph.tags,
                                projects = graph.projects,
                                goals = graph.goals,
                                reviews = graph.reviews,
                                habits = graph.habits,
                                events = graph.events,
                                settings = graph.settings,
                                reminders = graph.reminders,
                                sync = graph.sync,
                                io = graph.io,
                                clock = LocalDateTime::now,
                            )
                        }
                        // The composer's chat, shared by the bottom bar of every place here; its thread
                        // lives as long as this entry, in memory only.
                        val chatViewModel = viewModel { newChat() }
                        val projectsViewModel = viewModel {
                            ProjectsViewModel(graph.projects, graph.tasks, graph.areas, graph.tags, graph.settings, graph.io, LocalDateTime::now)
                        }
                        // A project item's chip in a list opens its project's board (docs/lists.md).
                        val openProject: (String) -> Unit = { id ->
                            projectsViewModel.select(id)
                            select(PlaceRules.PROJECTS)
                        }
                        val placesViewModel = viewModel {
                            PlacesViewModel(
                                graph.tasks,
                                graph.habits,
                                graph.goals,
                                graph.reviews,
                                graph.wants,
                                graph.lifeGoals,
                                graph.quotes,
                                graph.tally,
                                graph.tallyDefaults.categories,
                                graph.settings,
                                graph.io,
                                LocalDateTime::now,
                            )
                        }
                        val placesState by placesViewModel.uiState.collectAsStateWithLifecycle()
                        val calendarViewModel = viewModel {
                            CalendarViewModel(
                                graph.tasks,
                                graph.reminderList,
                                graph.areas,
                                graph.tags,
                                graph.projects,
                                graph.habits,
                                graph.events,
                                graph.settings,
                                graph.io,
                                LocalDateTime::now,
                            )
                        }
                        val syncStatus by graph.sync.status.collectAsStateWithLifecycle()
                        // Every place wears the same top bar actions.
                        val actions: @Composable () -> Unit = {
                            MainActions(
                                sync = syncStatus,
                                onSyncNow = listsViewModel::refresh,
                                mark = SettingsMark.of(updateWaiting, problems),
                                onOpenPlan = { backStack.add(PlanKey) },
                                onOpenSettings = { backStack.add(SettingsKey) },
                            )
                        }
                        // Leaving Places ends pin editing, so it never waits half done.
                        LaunchedEffect(place) { if (place != PlaceLook.HUB) placesViewModel.stopEditing() }
                        MainScreen(
                            current = place,
                            pins = pins,
                            placesCount = placesState.count,
                            onSelect = ::select,
                        ) { screen ->
                            when (screen) {
                                PlaceLook.LISTS -> ListsScreen(
                                    viewModel = listsViewModel,
                                    chat = chatViewModel,
                                    onOpenPlan = { backStack.add(PlanKey) },
                                    onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                    onOpenGoals = { backStack.add(GoalsKey) },
                                    onOpenHabits = { backStack.add(HabitsKey) },
                                    tab = listTab,
                                    actions = actions,
                                    onBack = backToHub,
                                    onOpenWant = { title ->
                                        wantTitle = title
                                        select(PlaceRules.WANTS)
                                    },
                                    onOpenReview = openReview,
                                    onOpenProject = openProject,
                                    onOpenDial = { select(PlaceRules.DIAL) },
                                )
                                PlaceRules.DIAL -> {
                                    val dialViewModel = viewModel(key = "dial-tab") {
                                        DialViewModel(graph.tasks, graph.habits, graph.events, graph.areas, graph.dial, graph.settings, graph.io, LocalDateTime::now)
                                    }
                                    DialScreen(
                                        viewModel = dialViewModel,
                                        onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                        onOpenPlan = { backStack.add(PlanKey) },
                                        actions = actions,
                                        onBack = backToHub,
                                    )
                                }
                                PlaceRules.PROJECTS -> ProjectsScreen(
                                    viewModel = projectsViewModel,
                                    onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                    actions = actions,
                                    onBack = backToHub,
                                )
                                PlaceRules.CALENDAR -> CalendarScreen(
                                    viewModel = calendarViewModel,
                                    chat = chatViewModel,
                                    onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                    actions = actions,
                                    onBack = backToHub,
                                    onOpenProject = openProject,
                                )
                                PlaceRules.HABITS -> {
                                    val habitsViewModel = viewModel(key = "habits-tab") {
                                        HabitsViewModel(graph.habits, graph.goals, graph.settings.dayStartHour, graph.io, LocalDateTime::now)
                                    }
                                    // A habit reminder's Log opens the habit's log dialog here.
                                    val logRequest by graph.habitLogRequested.collectAsState()
                                    HabitsScreen(
                                        viewModel = habitsViewModel,
                                        chat = chatViewModel,
                                        onBack = backToHub,
                                        actions = actions,
                                        logRequest = logRequest,
                                        onLogRequestSeen = graph::habitLogOpened,
                                    )
                                }
                                PlaceRules.GOALS -> {
                                    val goalsViewModel = viewModel(key = "goals-tab") {
                                        GoalsViewModel(graph.goals, graph.tasks, graph.habits, graph.settings, graph.io, LocalDateTime::now)
                                    }
                                    GoalsScreen(viewModel = goalsViewModel, chat = chatViewModel, onBack = backToHub, actions = actions)
                                }
                                PlaceRules.REVIEWS -> {
                                    val reviewsViewModel = viewModel(key = "reviews-tab") {
                                        ReviewsViewModel(graph.reviews, graph.settings, graph.io, LocalDateTime::now)
                                    }
                                    ReviewsScreen(
                                        viewModel = reviewsViewModel,
                                        onBack = backToHub,
                                        onOpen = openReview,
                                        actions = actions,
                                    )
                                }
                                PlaceRules.STATS -> {
                                    val statsViewModel = viewModel(key = "stats-tab") {
                                        StatsViewModel(
                                            tasks = graph.tasks,
                                            goals = graph.goals,
                                            habits = graph.habits,
                                            reviews = graph.reviews,
                                            projects = graph.projects,
                                            wants = graph.wants,
                                            tally = graph.tally,
                                            tallyCategories = graph.tallyDefaults.categories,
                                            settings = graph.settings,
                                            io = graph.io,
                                            clock = LocalDateTime::now,
                                        )
                                    }
                                    StatsScreen(viewModel = statsViewModel, onBack = backToHub, actions = actions)
                                }
                                PlaceRules.FOCUS -> {
                                    val focusViewModel = viewModel(key = "focus-tab") {
                                        FocusViewModel(graph.tasks, graph.areas, graph.tags, graph.projects, graph.settings, graph.io)
                                    }
                                    FocusScreen(viewModel = focusViewModel, onBack = backToHub, actions = actions)
                                }
                                PlaceRules.TASKS -> {
                                    val tasksViewModel = viewModel(key = "tasks-tab") {
                                        AllTasksViewModel(graph.tasks, graph.areas, graph.tags, graph.projects, graph.io)
                                    }
                                    AllTasksScreen(
                                        viewModel = tasksViewModel,
                                        onBack = backToHub,
                                        onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                        actions = actions,
                                        onOpenProject = openProject,
                                    )
                                }
                                PlaceRules.ARCHIVE -> {
                                    val archiveViewModel = viewModel(key = "archive-tab") { ArchiveViewModel(graph.tasks, graph.areas, graph.tags, graph.projects, graph.io) }
                                    ArchiveScreen(
                                        viewModel = archiveViewModel,
                                        onBack = backToHub,
                                        onOpenTask = { id -> backStack.add(TaskKey(id)) },
                                        actions = actions,
                                        onOpenProject = openProject,
                                    )
                                }
                                PlaceRules.WANTS -> {
                                    val wantsViewModel = viewModel(key = "wants-tab") {
                                        WantsViewModel(graph.wants, graph.settings.dayStartHour, graph.io, LocalDateTime::now)
                                    }
                                    WantsScreen(
                                        viewModel = wantsViewModel,
                                        onBack = backToHub,
                                        actions = actions,
                                        chat = chatViewModel,
                                        addTitle = wantTitle,
                                        onAddShown = { wantTitle = null },
                                    )
                                }
                                PlaceRules.LIFE_GOALS -> {
                                    val lifeGoalsViewModel = viewModel(key = "life-goals-tab") {
                                        LifeGoalsViewModel(graph.lifeGoals, graph.lifeGoalPictures, graph.settings.dayStartHour, graph.io, LocalDateTime::now)
                                    }
                                    LifeGoalsScreen(
                                        viewModel = lifeGoalsViewModel,
                                        onBack = backToHub,
                                        actions = actions,
                                        focus = lifeGoalRequested,
                                        onFocused = graph::lifeGoalOpened,
                                    )
                                }
                                PlaceRules.QUOTES -> {
                                    val quotesViewModel = viewModel(key = "quotes-tab") { QuotesViewModel(graph.quotes, graph.io) }
                                    QuotesScreen(viewModel = quotesViewModel, onBack = backToHub, actions = actions)
                                }
                                PlaceRules.TALLY -> {
                                    val tallyViewModel = viewModel(key = "tally-tab") {
                                        TallyViewModel(
                                            tracker = graph.tallyTracker,
                                            tally = graph.tally,
                                            projects = graph.projects,
                                            defaults = graph.tallyDefaults.categories,
                                            dayStartHour = graph.settings.dayStartHour,
                                            io = graph.io,
                                            clock = LocalDateTime::now,
                                        )
                                    }
                                    TallyScreen(viewModel = tallyViewModel, onBack = backToHub, actions = actions)
                                }
                                else -> PlacesScreen(viewModel = placesViewModel, onOpen = ::select, actions = actions)
                            }
                        }
                    }
                    entry<GoalsKey> {
                        val goalsViewModel = viewModel { GoalsViewModel(graph.goals, graph.tasks, graph.habits, graph.settings, graph.io, LocalDateTime::now) }
                        GoalsScreen(viewModel = goalsViewModel, chat = viewModel { newChat() }, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<ReviewsKey> {
                        val reviewsViewModel = viewModel { ReviewsViewModel(graph.reviews, graph.settings, graph.io, LocalDateTime::now) }
                        ReviewsScreen(
                            viewModel = reviewsViewModel,
                            onBack = { backStack.removeLastOrNull() },
                            onOpen = openReview,
                        )
                    }
                    entry<StatsKey> {
                        val statsViewModel = viewModel {
                            StatsViewModel(
                                tasks = graph.tasks,
                                goals = graph.goals,
                                habits = graph.habits,
                                reviews = graph.reviews,
                                projects = graph.projects,
                                wants = graph.wants,
                                tally = graph.tally,
                                tallyCategories = graph.tallyDefaults.categories,
                                settings = graph.settings,
                                io = graph.io,
                                clock = LocalDateTime::now,
                            )
                        }
                        StatsScreen(viewModel = statsViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<ReviewKey> { key ->
                        val reviewViewModel = viewModel(key = "${key.kind}-${key.periodStart}") {
                            ReviewViewModel(
                                kind = key.kind,
                                periodStart = LocalDate.parse(key.periodStart),
                                reviews = graph.reviews,
                                tasks = graph.tasks,
                                areas = graph.areas,
                                goals = graph.goals,
                                habits = graph.habits,
                                prompts = graph.prompts,
                                rituals = graph.rituals,
                                io = graph.io,
                                today = graph::today,
                                tally = graph.tally,
                                tallyCategories = graph.tallyDefaults.categories,
                            )
                        }
                        ReviewScreen(viewModel = reviewViewModel, onClose = { backStack.removeLastOrNull() })
                    }
                    entry<HabitsKey> {
                        val habitsViewModel = viewModel { HabitsViewModel(graph.habits, graph.goals, graph.settings.dayStartHour, graph.io, LocalDateTime::now) }
                        HabitsScreen(viewModel = habitsViewModel, chat = viewModel { newChat() }, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<PlanKey> {
                        val planViewModel = viewModel {
                            PlanViewModel(
                                tasks = graph.tasks,
                                areas = graph.areas,
                                tags = graph.tags,
                                projects = graph.projects,
                                settings = graph.settings,
                                io = graph.io,
                                clock = LocalDateTime::now,
                                onFinished = graph::planTomorrowFinished,
                            )
                        }
                        PlanScreen(viewModel = planViewModel, onClose = { backStack.removeLastOrNull() })
                    }
                    entry<SettingsKey> { settingsPage(SettingsPage.MAIN) }
                    entry<SettingsPageKey> { key -> settingsPage(SettingsPage.of(key.page)) }
                    entry<ConnectorKey> {
                        val connectorViewModel = viewModel { ConnectorViewModel(graph.connectorLinks, graph.appInfo.backend.url, graph.io) }
                        ConnectorScreen(viewModel = connectorViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<PcSignInKey> {
                        val pcSignInViewModel = viewModel { PcSignInViewModel(graph.pcSignInApprovals, graph.io) }
                        PcSignInScreen(viewModel = pcSignInViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<AboutKey> {
                        AboutScreen(info = graph.appInfo, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<ActivityKey> {
                        val activityViewModel = viewModel { ActivityViewModel(graph.activity, graph.sync::request, graph.io) }
                        ActivityScreen(viewModel = activityViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<TaskKey>(metadata = transitions.task()) { key ->
                        val taskViewModel = viewModel(key = key.id) {
                            TaskViewModel(key.id, graph.tasks, graph.areas, graph.tags, graph.steps, graph.goals, graph.projects, graph.io, today = graph::today)
                        }
                        TaskScreen(viewModel = taskViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                    entry<ArchiveKey> {
                        val archiveViewModel = viewModel { ArchiveViewModel(graph.tasks, graph.areas, graph.tags, graph.projects, graph.io) }
                        ArchiveScreen(
                            viewModel = archiveViewModel,
                            onBack = { backStack.removeLastOrNull() },
                            onOpenTask = { id -> backStack.add(TaskKey(id)) },
                        )
                    }
                    entry<AreasKey> {
                        val areasViewModel = viewModel { AreasViewModel(graph.areas, graph.tags, graph.projects, graph.io) }
                        AreasScreen(viewModel = areasViewModel, onBack = { backStack.removeLastOrNull() })
                    }
                },
            )
        }
    }
}

// A system settings page, or the phone's Settings where a maker left that page out.
private fun openSystemPage(context: Context, page: Intent) {
    try {
        context.startActivity(page)
    } catch (_: ActivityNotFoundException) {
        context.startActivity(Intent(Settings.ACTION_SETTINGS))
    }
}
