# Pitfalls

Mistakes this project has already made, kept short so they are not made twice. Add one when a bug
took longer to find than to fix.

## Supabase Auth can't read a user made by a plain insert

2026-10-15, GM-93. The pc-sign-in endpoint test inserted its user into `auth.users` by SQL, like the
other tests do, and then asked Auth's admin API for a code for it. Auth answered 500, and its log said
`Scan error on column index 3, name "confirmation_token": converting NULL to string is unsupported`
(then the same for `created_at`). Row security and PostgREST never read those columns, so inserted
users work everywhere else. A test that goes through Auth itself (`generate_link`, `verify`) must
make its user with `POST /auth/v1/admin/users` and the service role key. `docker logs
supabase_auth_goalmaker` shows the real error behind a bare 500.

## A merge to main cancelled the one before it

2026-10-02, the CI review. CI's concurrency group was `ci-${{ github.ref }}` with
`cancel-in-progress: true`, so on `main` every merge cancelled the run of the merge before it. 9 of
the last 30 CI runs on `main` ended as cancelled, and those commits never got checked. It looked
like ordinary noise in the run list. The group is now the pull request number, or the commit for a
push, and only pull request runs cancel (docs/setup/ci.md). Related: a required check that is
skipped at the job level counts as passed, so a required job must not depend on a job that can fail
and leave it skipped; the Android and Windows jobs run with `!cancelled()` and check everything when
the changes job failed.

## Scan the code crashed every release build, and debug builds were fine

2026-11-23, 1.17.0. Tapping "Scan the code" in Sign in on a PC threw
`NullPointerException: Attempt to invoke virtual method 'Class Object.getClass()' on a null object
reference` inside Play services' code scanner (`zzny.<init>`, behind `GmsBarcodeScanning.getClient`).
Only release builds run R8, and R8 broke ML Kit's component setup. Fixed with keep rules for
`com.google.mlkit.**` and `com.google.android.gms.internal.mlkit_**`; `ScannerKeepRulesTest` guards
them. The phone's own crash log had the stack: `adb shell dumpsys dropbox --print data_app_crash`.
To reproduce without the phone, build `assembleMinified` (the R8 dev build) and run it on an
emulator. That build hides this row, because a local-only dev build has no account; to reach the
screen, remove the `localOnly` early return in `AccountRows` for the test. The scanner call is now
wrapped, so a failure shows the emailed-code message instead of crashing.

## The widgets showed a header over an empty card, and taps did nothing

2026-10-02, the first look at the widgets on an emulator (`android/tools/check-widgets.ps1`). Three
bugs, none of which unit tests or the 1.9.1 R8 fix could see:

- **A Spacer with only padding fills the widget.** Today and Habits had
  `Spacer(GlanceModifier.padding(top = 6.dp))` under the header. Glance gave that Spacer all the room
  left, so every row was laid out below the bottom edge. Debug builds too. The uiautomator dump told
  it: a `FrameLayout` with bounds over the whole card right under the header. Give a Spacer a
  `height` or a `width`; `WidgetLayoutTest` applies the RemoteViews at a widget's size and checks
  each row is inside.
- **R8 drops the constructor Glance makes a tap callback with.** `actionRunCallback<T>()` keeps the
  class name, and Glance builds the callback by reflection, which R8 cannot see. Every tap on a row
  logged `NoSuchMethodException: CompleteTaskAction.<init> []` under the tag `GlanceAppWidget`, in
  release builds only. Fixed with `-keep class * implements ...ActionCallback { <init>(); }`.
- **A redraw within about 45 seconds kept the old rows.** Glance keeps a widget's session running
  after it draws, and `update()` on a running session only recomposes: `provideGlance` does not run
  again, so whatever it read before `provideContent` stays. The second of two quick taps changed the
  task but not the widget, and a sync right after placing a widget left it empty. Each redraw now
  bumps a value in the widget's Glance state and `Widgets.fresh` reads the rows again on it.

Also: widgets were only drawn again after a background sync, not after a change in the app or a
sync in the front. `AppGraph` now watches the tables they read.

## R8 folds Glance widget classes together, and updateAll draws into the wrong widgets

2026-10-02. On the 1.9.0 release APK the owner saw the Today and Habits widgets not showing what they
should. After a sync or a tap, the Today and quick-add widgets were drawn with the Habits rows, and
the Goals widget with the Motivation widget's lines. Debug builds were fine, because R8 only runs on
release. R8's class merging had folded `TodayWidget`, `HabitsWidget` and
`QuickAddWidget` into one class (`u52`, with a hidden id field), and `GoalsWidget` with
`MotivationWidget` into another. Glance's `updateAll` and `getGlanceIds` find a widget's placed
copies by `javaClass.canonicalName`, so `TodayWidget().updateAll()` drew Today into every widget of
the group, then `HabitsWidget().updateAll()` drew over all of them. The launcher's own half-hourly
update was right, which made it look random. To see it, run `dexdump` on
`build/intermediates/dex/release/minifyReleaseWithR8/classes.dex` and compare the field types of the
`*WidgetReceiver` classes: the same type in two receivers means merged classes. The fix:
`-keep,allowshrinking class * extends androidx.glance.appwidget.GlanceAppWidget` in
`proguard-rules.pro`, and `Widgets` now draws by the launcher's ids per receiver
(`AppWidgetManager.getAppWidgetIds(ComponentName)`), never by `updateAll`. The same goes for any
library that looks a class up by its name at run time.

## WPF UI's dictionaries must load before GoalMaker's

2026-10-02, moving onto `DotNetLib.Tray`. The first try kept GoalMaker's dictionaries in App.xaml
and put the kit's (WPF UI's themes and controls) in front of them from `OnStartup`. Most pages
rendered, but the mini window snapshot failed with "Cannot find resource named
'Wpf.Ui.Controls.Button'": a style inside a template in `ListTemplate.xaml` is based on
`{StaticResource {x:Type ui:Button}}`, and WPF looks that up while the dictionary loads, not when the
template is used. Inserting WPF UI's dictionaries in front later does not help. `Theming/AppResources`
now merges the kit's dictionaries first and then GoalMaker's, in code, and App.xaml holds none.
Closed off by: `PageSnapshots` loads the same merge, and `MiniWindowsInEveryTheme` fails with the
message above when the order is wrong (checked). Explicit snapshots run one at a time, because they
share one `Application`.

## WPF UI fills its accent keys from Windows, or from shades of its own

2026-10-01. The owner saw a violet Plan tomorrow button and Send button next to a red title and red
checks. WPF UI colors primary buttons, toggles, checks and selections from dozens of accent keys.
On its first look at the application's resources it writes Windows' accent into them, and
`ApplicationAccentColorManager.Apply` turns any color into darker shades (light mode) or lighter,
greyer ones (dark mode), with black or white text by a brightness guess. Its theme dictionaries also
bake some of them into brushes once. None of those are GoalMaker colors. `ThemeApplier` now sets
every one of these keys itself on each Apply: the theme's primary, and onPrimary for text on it
(`ThemeApplierTests` seeds Windows' accent first and checks each key in every theme and mode). In
this case the violet was the theme's own primary, though: Electric pairs a violet primary
(buttons, send) with a coral accent (title, checks, section labels), by design. Before chasing a
color that "doesn't change", compare it with the theme's `primary` and `accent` in
`contracts/design/themes.json`, and with Windows' accent color.

## A Scaffold's bottomBar slot adds no insets

2026-10-01. The review's Next button sat under the phone's three-button navigation bar. The app
draws edge to edge, and Scaffold gives its `bottomBar` slot the whole bottom of the window. Material's
`NavigationBar` and `BottomAppBar` pad themselves for the navigation bar, so screens that use them
look right, but a plain `Row` or `Column` in that slot does not. `imePadding()` alone only helps while
the keyboard is up. Give a hand-made bar `navigationBarsPadding().imePadding()`;
`tools/check_accessibility.py` now fails on a `bottomBar` without it. Also, `padding(padding)` from a
Scaffold does not consume insets: follow it with `consumeWindowInsets(padding)` before `imePadding()`,
or the navigation bar is counted twice.

## An italic word swallows the space after it on Windows

2026-10-01. "The bank call moved *four* times" read "fourtimes" in notes and letters. The parser and
the runs were fine: the space was its own upright run. Each Windows font file is one face with its
own family name ("GoalMaker Archivo 400"), so `FontStyle = Italic` has no italic face to pick, and
WPF slants the upright glyphs instead. The slant moves the top of the last letter right, over the
space, while the advance width stays the same. Check with `Typeface.TryGetGlyphTypeface`:
`StyleSimulations.ItalicSimulation` means the italic is fake. Ship a real italic face when the family
has one (`tools/build_windows_fonts.py`), and leave room after a slanted word when it doesn't
(`GM.ItalicGap`).

## An AppPage value must be named after its page

2026-11-21, adding the All tasks place (GM-108). `StartupSmokeTests.ADevBuildStartsAndOpensEveryPage`
opens every `AppPage` value and waits for a page type called `<value>Page`. `AppPage.Tasks` opened
`AllTasksPage`, so the test waited 30 s and failed, though the page itself worked. Name the enum value
after the page class (`AppPage.AllTasks` for `AllTasksPage`). When adding a place on Windows, also
update every place list in `PlacesViewModelTests` and `PlacesHubViewModelTests`, including the
first label under All places.

## A missing place case in Label() falls through to Nav.Settings

2026-11-11, adding the focus place. `PlacesViewModel.Label()` has a switch that maps each place
string to its string key, with `_ => "Nav.Settings"` as the catch-all. Adding a new place to
`PlaceRules.Places` without also adding a case there made Label() return "Nav.Settings" for the new
place. The symptom was a flaky Go-to test: searching for "nav.s" returned the new place as a match
because "Nav.Settings" contains "nav.s". The fix is obvious once found, but the catch-all hid it
completely at runtime. When adding a place, add its case to `Label()` at the same time.

## Ordering by a column the select turned into text

2026-10-01, PR 36. The connector's `get_activity` selected `id::text as id` and then said `order by
id desc`. Postgres sorts by the output column of that name, which is the text, so change 99 came
before change 105. Nothing showed until a test run wrote its hundredth change: the wants step then
could not find the decision it had just made among the "newest" ten. Order by the table's own column
(`activity_log.id`), or cast in the select under another name.

## The endpoint test fails once right after an edit

2026-09-28 and 2026-09-30. `supabase functions serve` reloads the function when a file under
`supabase/functions` changes, and a test run that starts a moment after an edit (or `deno fmt`) can
hit it halfway: steps fail at random, often `get_activity` missing rows it just wrote, and the next
run passes. Wait a few seconds after editing before running `endpoint_test.ts`, and rerun once before
chasing a failure that only an edit could explain.

## Deleting a merged base branch closes the pull request stacked on it

2026-09-29, M8-06 and M8-07. #10 was stacked on #9's branch. Merging #9 with `--delete-branch` did
not move #10 to `main`: GitHub closed it, and a closed pull request can't be retargeted, so it had to
be opened again as #11. Merge the lower one without deleting its branch, retarget the one above to
`main` (`gh pr edit <n> --base main`), and only then delete the branch.

## A dev build signs in to the cloud when GoalMaker.local.props names it

2026-09-28. `windows/GoalMaker.local.props` sets `GoalMakerSupabaseUrl` for release builds, and
`Directory.Build.props` imports it for every build, so a plain `dotnet build` dev app pointed at the
cloud project. The sign-in screen's footer names the backend; check it before signing in. For a local
check, build with `-p:GoalMakerSupabaseUrl=http://127.0.0.1:55321` and the local publishable key.

## A remote that never answers is a full resync every run

2026-09-23, dev builds without sign-in. The first local-only sync pushed to a remote that keeps
nothing and pulled from it too. Every write vanished about two seconds later, with no error: a table
that has never pulled has no watermark, `SyncRules.needsFullResync` says a table with no watermark
starts over, and starting over clears every row without a pending change before pulling, which then
brought nothing back. The outbox counter was the tell: seven pushes, empty tables. A local-only
`SyncEngine` now only pushes (`pulls = false`), and `SyncEngineTest` runs it twice over a row.

## A view model test waits on its state once

2026-09-23, the Made by switch. A Robolectric test that read `uiState.first { ... }`, changed the
view model's filter, and read `uiState.first { ... }` again hung until
`UncompletedCoroutinesError: After waiting for 1m, the test body did not run to completion`. The
first read passed; the second never saw the new state. The state comes from `stateIn(viewModelScope,
WhileSubscribed(...))`, whose work runs on the main looper, and most likely nothing runs that looper
while `runTest` waits a second time. Set everything up first, then wait once, and give each state its
own test, the way `GoalsViewModelTest` already did (`ProjectsViewModelTest`).

## A queued row must fill every column the server needs

2026-09-20, M5. Saving the composer's `+Project` and `?` set `item_type` and `board_column` on a new
task but left `priority` alone, so the outbox queued an explicit `null` and Postgres refused the push
with `23502: null value in column "priority" violates not-null constraint`. **A null in the payload
defeats the column's default**: the default only applies to a column the insert leaves out, and the
replica sends every column the synced-tables contract names.

This is now closed off rather than remembered: `contracts/schemas/synced-tables.json` says which
columns the server needs a value in, `tools/check_synced_tables.py` keeps that equal to the server
and lets the replica be laxer but never stricter, and `NewRows` refuses to create a row that misses
one, so the failure lands at the write with a message naming the column instead of at the push.
`RequiredColumnsTest` (and `RequiredColumnsTests`) walk every list and every synced table.

Closing it found a second live case the one-column fix had missed: a repeating task's next
occurrence carried no `item_type` or `priority` either, so every repeat would have been refused.

## Docker Desktop leaves a socket it cannot open again

Docker Desktop keeps its pipes and sockets in `%LOCALAPPDATA%\Docker\run`. Killed or crashed, it can
leave entries there that Windows lists but will not open: every delete and rename fails with "The
file cannot be accessed by the system", from Explorer, `del`, `rm` and .NET alike. The next start
then dies with

```
starting services: initializing Ingest server: listening on unix://...sailor-ingest.sock:
rename ...: The file cannot be accessed by the system.
```

and no amount of clearing helps, because the files are exactly what cannot be cleared. A directory,
though, can be renamed while its children cannot be touched, so leaving the whole folder behind lets
Docker Desktop make a clean one. `tools/fix-docker.ps1` does that and starts it again:

```powershell
powershell -ExecutionPolicy Bypass -File tools\fix-docker.ps1
```

The folders left behind stay until a restart of Windows clears the orphans, which is also the one
thing that always fixes this; the script removes the old ones once they have become deletable.

**Started from an agent, it happens every time.** 2026-09-28: Claude's desktop app is a packaged
app, and Docker Desktop started from its shell with `Start-Process` inherits the package's file
redirection. Its sockets then land in the package's own cache (`AppData\Local\Packages\Claude_...`),
where Windows can't open them even when they are brand new, so a clean `run` folder fails the same
way on the very next socket. Renames made from that shell only touch the redirected copy. Start it
outside the package, through Explorer, which `tools/fix-docker.ps1` now does:
`explorer.exe "C:\Program Files\Docker\Docker\Docker Desktop.exe"`. Never pick Reset to factory
defaults; it wipes images and volumes.

## The apps' tests never meet the server

The same bug: both apps' tests run against a test replica with a fake remote, so nothing there can
refuse a row. Only the connector's endpoint test and running the apps against the local stack reach
real constraints. After changing what a row carries, add a task in a running app against
`npx supabase start`, not only in the tests.

## Every migration needs its before and after fixtures

2026-09-20. `0012_task_moves.sql` shipped without `supabase/migration-tests/0012_before.sql`, and the
harness stops at the first migration that has none, so the whole chain went unchecked from M4 until
someone ran it. `python tools/supabase_migrations.py test` says exactly which file it wants; run it
with the migration, not later.

## WPF will not show a maximized window without activating it

2026-09-20, M6. `Show()` throws "Cannot show Window when ShowActivated is false and WindowState is
set to Maximized", so GoalMaker died at start-up whenever a window left maximized was launched with
`--no-activate`, which is how the dev guides and start-up scripts launch it. A window in that state
goes up normal and is maximized once it is on screen (`WindowShow.Plan`).

## A test that formats a date or a time must format it the way the code does

2026-09-20 and 2026-09-18. `"14,20 SEP"` and `"18:00"` are one machine's calendar and clock. A
culture that writes `Sept` or `6:00 PM` fails a test that hard-codes them. Build the expected text
with the same `CultureInfo.CurrentCulture` format the view model uses.

## CI that has never run proves nothing

The first push of this repository was 2026-09-20, so every check had been green only on one machine
until then. Two of the pitfalls above were waiting in `main` the whole time.

## A debug build is signed per machine

An Android debug APK is signed with `~/.android/debug.keystore`, which differs on every machine and
is not the release key on the backup drive. A phone that holds a debug build from another machine
cannot be updated in place: `adb uninstall com.goalmaker.app.debug` first, which clears that app's
replica, so check its outbox is empty before doing it.

## A lock drawn on the way out is still in the recent apps preview

2026-09-22, the phone's app lock. The lock is put up as the app leaves the screen rather than when
it comes back, which is right, but it is not enough on its own: Android takes the preview picture of
a task as the activity stops, before the new state has a frame to draw itself in, so the card in
recent apps kept showing the screen the owner had just been on. Unit tests all passed, because the
lock state was correct the whole time; only opening recents on a real phone showed it. An activity
that covers something asks for that picture not to be taken at all, with
`setRecentsScreenshotEnabled(false)` from API 33.

## WPF UI's text box keeps its underline with BorderThickness 0

2026-10-01, the chat UI polish. `ui:TextBox` draws its bottom line in a separate `AccentBorder` with a
fixed thickness, so `BorderThickness="0"` and a clear background still left a line inside the
composer's pill. Override its brush keys in the box's own resources instead
(`TextControlElevationBorderBrush`, `TextControlFocusedBorderBrush`, `ControlStrokeColorDefaultBrush`
and the `TextControlBackground*` brushes) and show focus on the container.

## A page snapshot taken out of its window ignores a theme switch

2026-10-01. `PageSnapshots` takes a window's content out to render it. Detached elements don't hear
the application's resources change, so applying another theme and saving again wrote the first
theme's picture under every name. Build the content again after each `ThemeApplier.Apply`.

## A StackPanel never scrolls, and a scroll viewer eats the wheel it cannot use

2026-10-15, GM-94. The Projects page kept its project list in a plain `StackPanel` beside the board, so
with many projects the rows ran off the bottom with no scroll bar. Keep the title and buttons fixed and
put only the rows in their own `ScrollViewer` (`ProjectListScroller`). Also, the board's inner sideways
`ScrollViewer` (vertical disabled) still marks the mouse wheel handled, so the wheel did nothing over the
board; `ProjectsPage.OnBoardWheel` handed it on to the page. Since GM-121 each column scrolls on its
own, so the wheel goes to the column under it. `ProjectsPageScrollTests` covers both.

## A problem reported on every run brings the Settings mark straight back

2026-10-18. The blue dot on the Settings item looked stuck. It was the unread-problem mark, not the
update badge (that one is an accent circle with a download arrow). Sync reports its problem on every
failed run, and each report made a fresh unread problem, so the dot came back the moment Settings
was opened and closed. The same kind with the same detail now keeps the problem as it was
(`contracts/vectors/problems.json`), and a problem that shows up while Settings is on screen is read
at once (`ProblemsViewModel.Open`).

## A release does not update the cloud backend

2026-11-23, GM-110 and GM-112. The Release workflow built and published the APK, the installer and the
manifest, and nothing else. It never ran `supabase db push` or `supabase functions deploy`, so 1.17.0
went out while the cloud lacked migrations 0029 and 0030 and ran older connector, assistant and
pc-sign-in functions. The new apps then talked to an old backend. The backend now has its own step:
`tools/release-backend.ps1 -Check` says what is behind, `-Apply` brings the cloud up to date, and the
release workflow runs it in a `backend` job (behind the `production` environment's approval) before
the apps are built, with a check after publishing. See docs/setup/signing-and-releases.md, section 4.

## `goAsync()` returns null the second time

2026-11-24, GM-114. `BroadcastReceiver.goAsync()` hands out the pending result once per broadcast. The
Life goals widget receiver called it after `super.onUpdate`, and Glance's `onUpdate` had already taken
it, so the `finish()` in the `finally` ran on null and crashed. Take it through
`AsyncBroadcast.of(this)` before the coroutine starts and call `finish()` in the `finally`; it ends the
broadcast once and does nothing when the system gave no result.

## The release backend step found no release tag

2026-11-24, GM-115. In the v1.17.1 run `tools/release-backend.ps1 -Apply` printed "no release tag
found" and deployed every Edge Function although v1.17.0 existed. A release run is a detached HEAD on
the tag being released, so the lookup must skip the tag on HEAD and take the next one that is an
ancestor (`Get-PreviousReleaseTag`, tested on a throwaway repository in `tools/test-release-backend.ps1`).
The checkout now also asks for tags (`fetch-tags: true`), and when no tag is found the output says how
many `v*` tags the clone has. With no tag at all, deploying every function stays the safe fallback.

## A hidden form still pays for its boxes

2026-11-24, GM-121. Switching projects on a big board spent about 100 ms in bindings while the view
model alone took under 1 ms. The project editor sat in the page collapsed, and every switch filled its
WPF UI text boxes with the next project's name, description and folder: about 45 ms for the name alone.
Collapsed elements are still made and still take their bindings. Put a form that shows only sometimes in
a `ContentControl` whose `Content` and `ContentTemplate` are set by a trigger while it shows. Find such
costs by timing the view model alone against the same change with the page bound (`ProjectsSpeedReport`).

## Every item's template is paid once per row drawn

2026-11-24, GM-121. A Projects card cost about 10 ms to draw on a busy PC: a `ui:Button` for its dots,
two `ui:SymbolIcon`s and its own `ContextMenu` with ten items. Draw marks as glyphs of
`Segoe Fluent Icons` in a `Run`, give the dots a plain `Button` template, share one menu and set its
`DataContext` when it opens, put hover and selection on the list item's template, and make the list
virtualize (`ListBox` with a `VirtualizingStackPanel`, a height it cannot grow past, `CanContentScroll`).

## MouseLeftButtonUp does not bubble

2026-11-24, GM-122. A test raised `MouseLeftButtonUpEvent` on a card's text and the `ListBoxItem` around
it never heard it: it is a direct event, which WPF raises on each element as the bubbling `MouseUp`
passes. Raise `UIElement.MouseUpEvent` with `MouseButton.Left` to stand in for a click.

## Taking a page out and putting it back in one pass fires no Loaded

2026-11-24, GM-122. A test set `RootVisual` to null and back to the page, and the page's `Loaded` never
ran. WPF posts Unloaded and Loaded and drops both when the element is back before they run. Let the
dispatcher run in between (`TabOrder.Settle()`).

## A pack URI fails with "Invalid port specified" before WPF starts

2026-11-24. `SettingsViewModelTests` failed when run on their own, or when the order of the test classes
changed: `ThemeApplier.Face` built `new Uri("pack://application:,,,/...")` before anything had
registered the pack scheme, which an `Application` does. Name the scheme through
`System.IO.Packaging.PackUriHelper.UriSchemePack`; reading it registers the scheme.

## A tap on a widget's scrolling list never arrives

2026-12-03, GM-126. A tap on a habit in the Habits widget did nothing on the owner's phone: no check-in,
no redraw, nothing in Problems, while a tap on a Today row worked. The habits sat in a `LazyColumn` (or
`LazyVerticalGrid`). Glance gives a list's items a fill-in intent, and the tap goes through its
`InvisibleActionTrampolineActivity` before the broadcast to the action callback; a plain row's tap is
the broadcast itself. Other apps report the same lost taps with Glance lists. Put rows that take a tap
in a plain `Column` or `Row`, at most ten children each (Glance drops the rest), and count what does
not fit in a "+N more" line, as `HabitsWidget` does. `WidgetLayoutTest` checks each habit row has a tap
of its own outside any list.
