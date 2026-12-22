# Contracts

Behavior that the Android app (Kotlin) and the Windows app (C#) must implement identically lives
here as data. Both test suites load the same files, so a disagreement fails CI in whichever app is
wrong. The Claude connector's TypeScript rules (`supabase/functions/_shared/rules/rules_test.ts`) run
the planning files too: lists, plan, recurrence, archive, the ritual ids in reminders, reviews, goals,
habits and projects, and `wants_test.ts`, `digest_test.ts`, `tally_test.ts`, `quickAdd_test.ts`,
`lifeGoals_test.ts`, `quotes_test.ts`, `focus_test.ts`, `allTasks_test.ts` and `tagRules_test.ts` run wants, the review
digest, Tally, the bottom bar's lines, life goals, quotes, the Focus Board, All tasks and tags.

| File | Rule | Kotlin test | C# test |
| --- | --- | --- | --- |
| `vectors/semantic-version.json` | Semantic version parsing, precedence, update offer policy | `SemanticVersionContractTest` | `SemanticVersionContractTests` |
| `vectors/release-manifest.json` | Release manifest signature check and validation | `ReleaseManifestContractTest` | `ReleaseManifestContractTests` |
| `vectors/release-channel.json` | Where the update channel's manifest, signature and artifacts live on GitHub Releases (ADR 0010) | `ReleaseChannelContractTest` | `ReleaseChannelContractTests` |
| `vectors/sync-merge.json` | Sync merge, full resync, pull start, timestamp form ([sync](../docs/sync.md)) | `SyncRulesContractTest` | `SyncRulesContractTests` |
| `vectors/composer.json` | The composer's shortcut grammar ([composer](../docs/composer.md)) | `ComposerParserContractTest` | `ComposerParserContractTests` |
| `vectors/quick-add.json` | What the bottom bar reads from a want, habit or goal line ([composer](../docs/composer.md#adding-on-wants-habits-and-goals)) | `QuickAddLinesContractTest` | `QuickAddLinesContractTests` |
| `vectors/lists.json` | What Today, Tomorrow and Inbox hold, and filtering by area and tag, which Projects, the calendar and the archive share ([lists](../docs/lists.md)) | `ListRulesContractTest` | `ListRulesContractTests` |
| `vectors/plan.json` | The Plan tomorrow ritual ([plan tomorrow](../docs/plan-tomorrow.md)) | `PlanRulesContractTest` | `PlanRulesContractTests` |
| `vectors/recurrence.json` | Repeating tasks and their occurrences ([repeating](../docs/repeating.md)) | `RecurrenceContractTest` | `RecurrenceContractTests` |
| `vectors/archive.json` | The archive of done tasks and its search ([archive](../docs/archive.md)) | `ArchiveContractTest` | `ArchiveContractTests` |
| `vectors/markdown.json` | The light Markdown in task notes ([archive](../docs/archive.md)) | `LightMarkdownContractTest` | `LightMarkdownContractTests` |
| `vectors/reminders.json` | Reminder times, quiet hours and snooze ([reminders](../docs/reminders.md)) | `ReminderRulesContractTest` | `ReminderRulesContractTests` |
| `vectors/reviews.json` | Review periods and ids, the prompt rotation and the reactive prompts ([reviews](../docs/reviews.md)) | `ReviewRulesContractTest`, `PromptRulesContractTest` | `ReviewRulesContractTests`, `PromptRulesContractTests` |
| `vectors/activity.json` | What an activity log entry did ([activity](../docs/activity.md)) | `ActivityRulesContractTest` | `ActivityRulesContractTests` |
| `vectors/goals.json` | Goal periods, the cascade, progress, copying, pace and its order, the chain a picked goal lights, and the quick log amount ([goals](../docs/goals.md)) | `GoalRulesContractTest` | `GoalRulesContractTests` |
| `vectors/habits.json` | Habit cadences, periods, streaks, the heatmap, rings, check-in ids, check-ins toward goals, which habits are due today and on Today, the Habits page's groups, where a habit stands today, the week's dots and Today's all done card ([habits](../docs/habits.md)) | `HabitRulesContractTest` | `HabitRulesContractTests` |
| `vectors/stats.json` | The stats numbers, project work apart and per project, and the review look back ([stats](../docs/stats.md)) | `StatsRulesContractTest` | `StatsRulesContractTests` |
| `vectors/all-tasks.json` | The All tasks place: which open tasks show, their groups by area and their order ([all tasks](../docs/all-tasks.md)) | `AllTasksRulesContractTest` | `AllTasksRulesContractTests` |
| `vectors/tags.json` | Tags that belong to an area or a project: what a tag picker offers, and Settings' groups ([lists](../docs/lists.md#tags)) | `TagRulesContractTest` | `TagRulesContractTests` |
| `vectors/focus.json` | The Focus Board's order, adding at the end, putting a task at a place, and what its add panel's search offers ([focus](../docs/focus.md)) | `FocusBoardRulesContractTest` | `FocusBoardRulesContractTests` |
| `vectors/projects.json` | Project boards: new items, moves, order ([projects](../docs/projects.md)) | `ProjectRulesContractTest` | `ProjectRulesContractTests` |
| `vectors/backup.json` | The export's format, what a restore refuses, and which row wins ([backup](../docs/backup.md)) | `BackupRulesContractTest` | `BackupRulesContractTests` |
| `vectors/calendar.json` | The week and month grids and what lands on a day ([calendar](../docs/calendar.md)) | `CalendarRulesContractTest` | `CalendarRulesContractTests` |
| `vectors/wants.json` | Want cooldowns, states, the ready notification, the stats block and the thresholds id ([wants](../docs/wants.md)) | `WantRulesContractTest` | `WantRulesContractTests` |
| `vectors/tally.json` | Tally: which category and project time goes to, editor folders, idle, daily totals and their ids, the twelve-week stats, and the Tally place's own-device look: a window's site or folder, the day by hour and the apps by category ([tally](../docs/tally.md)) | `TallyRulesContractTest` | `TallyRulesContractTests` |
| `vectors/life-goals.json` | Life goals: time left, order, and the why reminder's hash, moment, life goal, look and next alarm ([life goals](../docs/life-goals.md)) | `LifeGoalRulesContractTest` | `LifeGoalRulesContractTests` |
| `vectors/quotes.json` | Quotes: cleaning the words and the author, their order, and when a widget's words are a quote already (phone only) ([quotes](../docs/quotes.md)) | `QuoteRulesContractTest` | `QuoteRulesContractTests` |
| `vectors/navigation.json` | Pinned places, the phone's limit of four, stored pins and the Places count (ADR 0014) | `PlaceRulesContractTest` | `PlaceRulesContractTests` |
| `vectors/settings.json` | The Settings page: section order, the chips or list only with 4+ sections, the current section (80 line, the bottom, a jump's target), the jump scroll's time, the jump and scroll hints with reduce motion, the Saved mark's timing, the update deep link ([design](../docs/design/spec.md#settings)) | `SettingsPageRulesContractTest` | `SettingsPageRulesContractTests` |
| `vectors/about.json` | Who made GoalMaker, the three links and their handles in order, and the author card's monogram ([about](../docs/about.md)) | `AboutContractTest` | `AboutContractTests` |
| `vectors/pc-sign-in.json` | The text in the PC's sign-in QR code and how the phone reads it, and the match numbers and the phone's three choices (ADR 0020, [sign-in](../docs/sign-in.md#the-pc-signs-in-with-the-phone)); the `pc-sign-in` function runs it too | `PcSignInCodeContractTest` | `PcSignInCodeContractTests` |
| `vectors/dial.json` | The Day Dial: day minutes and angles, lanes, booked twice, making room, over and free, what a drag or hold ends in, and the light by the hour ([day dial](../docs/day-dial.md)) | `DialRulesContractTest` | `DialRulesContractTests` |
| `schemas/release-manifest.schema.json` | Shape of the manifest in the update channel | (documentation) | (documentation) |
| `schemas/synced-tables.json` | Every synced column once, for both replicas and the JSON mapping | (`tools/check_synced_tables.py`) | (`tools/check_synced_tables.py`) |
| `design/themes.json` | The four themes' tokens, and each theme's Settings highlight ([design](../docs/design/spec.md)) | `DesignTokensTest` | `DesignTokensTests` |
| `design/logo.json` | The mark's shape, written by `tools/generate_app_icon.py`; each theme colors it | `DesignTokensTest` | `DesignTokensTests` |

`content/prompts.json` is not a vector file but shipped content: the review prompt library both
apps and the connector read ([reviews](../docs/reviews.md)). `tools/check_prompts.py` validates it,
and the rotation over it is pinned by `vectors/reviews.json`.

`content/tally-rules.json` is shipped content too: Tally's default categories and sorting rules
([tally](../docs/tally.md)). `tools/check_tally_rules.py` validates it, and the matching over it is
pinned by `vectors/tally.json`.

## Rules for changing a contract

- Add cases; don't rewrite existing ones unless the behavior deliberately changes.
- Bump the file's `schema` number when the file format changes.
- Change both implementations in the same commit as the vector change.
- `release-manifest.json` is generated by `tools/generate_manifest_vectors.py` with throwaway keys;
  no private key is stored anywhere in the repository.
