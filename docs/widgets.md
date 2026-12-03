# The home screen widgets

Six Glance widgets put the day, the goals and the life goals on the phone's home screen (spec,
stories 85 to 87 and 117).
They read the device's replica, so they show what the app shows, and the ones that change anything
write through the outbox, so a tap syncs like any other change and turns up on the PC.

## Today

The tasks still open today, in the order Today lists them: top priorities first, then the ones with a
time, then the rest. The header counts what is behind ("Today · 1 of 3 done"). A tap on a row finishes
that task, so the row leaves the widget and the header moves; a tap anywhere else opens the app. A day
with nothing planned has nothing to count: the header says only "Today", over "Nothing planned
today." Once every task is done, the count stays and the line says "All done for today." A project
item names its project in small muted text after the title, as the lists' chip does
([lists](lists.md)); renaming or deleting the project draws the widget again.

## Habits

The habits on Today: due today, not paused, and not kept off Today ([habits](habits.md)). The header
counts the ones left the way Today does, so a limit or a skipped habit never holds it up.
The widget shows every habit that fits its real size (`SizeMode.Exact`); when the widget is at least
220 dp wide and the habits don't fit one column, they sit in two columns of compact tiles, a long name
cut so its count stays visible (the owner's board item "Habits widget doesn't include more than 7
habits well"). Habits that still don't fit are counted in a "+N more" line, which opens the app
(`WidgetContent.habitFit`). A 3 by 2 widget holds about four rows, so eight habits in two columns.

The habits are plain rows, not a scrolling list. From October to December 2026 they scrolled, and on
the owner's phone a tap on a habit did nothing at all (GM-126): a tap on a list item goes through
Glance's trampoline activity, while a plain row's tap reaches `CheckInHabitAction` directly, as a Today
row's does ([pitfalls](pitfalls.md#a-tap-on-a-widgets-scrolling-list-never-arrives)). Glance draws at
most ten children in a column, so the widget stacks at most ten rows (twenty habits in two columns).
Each has a mark for whether its period is met, its emoji and, for a habit that counts something, how
far it has got. One tap checks a habit in, exactly as tapping its ring in the
app does. A habit measured by an amount fills the rest of the day's target in that tap, as the app's
button does ([habits](habits.md), "One tap"); once the target is reached, or for a limit, its row
opens the app instead of guessing a value.

## Focus Board

The Focus Board's items in the board's own order (`FocusBoardRules`), each with its deadline or
planned date when it has one. The widget shows everything that fits its real size
(`SizeMode.Exact`), and the list scrolls inside it when the board is longer (up to 60 items). When
items are out of sight, a "+N more" line under the list says how many (`WidgetContent.focusFit`), and
a tap on it, a row or the background opens the app. The widget used to cut the board at 8 rows in a
plain column, so a tall widget still showed only the top few ("the focus board widget doesnt seem to
display everything it can", GM-118).

## Goals

The Goals screen's four rings, this year, month, week and today, each with how much of its goals is
done and "N of M hit" under it. The rings come from the screen's own board (`GoalBoard`), so the
progress and pace rules are the same and a dropped goal stays off. Glance has no ring that shows an
amount, so `RingBitmap` draws each one as a picture, with the ring's description for TalkBack. The
rings take the size the widget is given. A tap opens the Goals place.

## Motivation

One of the owner's [quotes](quotes.md) ("Free time is not wasted time") with its author under it, or
their goals for this week, this month or this year as plain written lines, in large calm type. Only
open goals are listed: a goal marked done or dropped leaves the widget, so it shows what is still to
reach. When every goal of that period is done, it says so instead of "No goals here yet". The type
follows the theme's headings (Track slants it) and shrinks to fit however the widget is sized
(`MotivationFit`): a short phrase fills it and a long list still shows.

Placing the widget opens its configure screen, which shows **Quote** or **Goals**; a long press on the
widget opens it again. Quote lists the saved quotes to pick one, and has a New quote field: words typed
there are added to the Quotes list on Save (or point at a quote with the same words), so they are never
kept only in the widget. Signed out, the widget keeps the typed words as its copy until the next
sign-in copies them.

What is picked is kept for that one widget, on this phone only (`MotivationStore`, keyed by the
widget's id): the mode, the goals' period, the picked quote's id and a copy of its words. The quote
mode keeps the stored id `text` from when it showed the owner's own words, so older setups read back.
The widget draws the quote's current words and author from the replica, so an edit on the PC reaches it
with the next sync; when the quote is gone (deleted, or the phone signed out), it draws the copy. The
goals are read from the replica each time the widget is drawn, so a new goal turns up with the next
sync. Several Motivation widgets can each show something else. A tap opens Goals when the widget shows
goals, and the configure screen when it shows a quote, so the owner can pick another.

Removing a widget forgets its setup, but no longer its words: they are a quote by then. Words a widget
kept before quotes are copied into the Quotes list once, at the first start signed in
(`MotivationQuotes.copyOld`, [quotes](quotes.md#keeping-the-words-the-widgets-already-had)), and the
widget is drawn again.

The configure screen only edits what that widget shows, so it is not behind the app lock, like the
widgets themselves ([sign-in](sign-in.md)).

## Quick add

A bar on the home screen (spec, story 87). Tapping it opens the composer over whatever was on
screen, with the keyboard already up and the app itself staying shut; **Today** on the right opens
the same box with the line already planned for today. The sparkle on the left, the composer's own
chat mark, opens the same box in chat mode ([assistant](assistant.md)): the thread shows above the
bar, and the box stays open for the answers until a tap outside closes it. The thread goes with the
box. Each of the widget's buttons is a pick of the composer's mode, the same pick as the switch in
the app, so the app's composer opens in the mode last picked. What is typed is a composer line like any
other, so `#tag`, `@Area`, `+Project`, a date and a time all work, and a line with no day waits in
the Inbox to be sorted later ([composer](composer.md)). Saving closes the box and returns the owner
where they were; a tap outside closes it without saving.

A home screen widget cannot hold a text field of its own, because the launcher draws it and has no
keyboard, so the typing happens in `QuickAddActivity`, a see-through window the widget starts.

## Life goals

One picture of an open life goal at a time, cropped to fill the widget, with its title and time left
on a dark band across the foot ([life goals](life-goals.md)). It goes through every picture of
every open life goal in the owner's order, the next every 30 minutes (`WidgetContent.lifeGoalSlides`
and `lifeGoalSlide`, by the clock, so a redraw at any time shows the right one). A life goal without
pictures shows its title, time left and why on the theme's colors. With none open it says how to
start. A tap opens the Life goals place on that life goal.

The launcher's update every 30 minutes (`updatePeriodMillis`) only recomposes a running Glance
session, which would keep the slide it read, so `LifeGoalsWidgetReceiver` turns it into a redraw
that reads again. A picture is read at about 720 pixels, since a widget's bitmaps go to the
launcher, and a picture that came down from the other device draws the widget again.

## How they are built

`ui/widget/` holds them: `WidgetContent` works out what each widget shows from the same rules the
screens use, which is what the tests cover; `TodayWidget`, `HabitsWidget`, `GoalsWidget`,
`MotivationWidget`, `QuickAddWidget` and `LifeGoalsWidget` draw it with Glance, the last one over `ui/capture/`, the
same composer the share sheet uses; `CompleteTaskAction` and `CheckInHabitAction` write the tap and
draw the widgets again. `WidgetSkin` takes the owner's theme and mode, so a widget matches the app
rather than the launcher. `WidgetOpen` opens the app, or the Goals place through the same kind of
request the wants notification uses.

The widget picker shows a preview of every widget on Android 12 and later (`res/layout/widget_*_preview.xml`). A preview is a fixed layout, drawn before any theme is
known, so it uses the default theme's colors, light or dark with the system.

A widget is drawn again after a tap on one, a second after the replica changes (a change made in the
app, or what a sync brings in, in the front or in the background), when the theme changes, and every
half hour by the launcher; a Motivation widget also as soon as its configure screen saves. `AppGraph`
watches the tables the widgets read (`WidgetData.TABLES`). `Widgets` draws them again by the ids the
launcher keeps for each receiver (`WidgetKind`), not with Glance's `updateAll`, which goes by the
drawing class: R8 once folded those classes together and each widget was drawn over with another's
rows ([pitfalls](pitfalls.md)). `proguard-rules.pro` keeps the widget classes apart, and keeps the
constructor Glance makes a tap callback with.

Glance keeps a widget's session running for about 45 seconds after it draws, and an update in that
time only composes again: `provideGlance` does not run, so rows it read would stay as they were. So
each redraw also leaves a new mark in the widget's Glance state (`Widgets.DRAWN`), and
`Widgets.fresh` reads the rows again when the mark changes. Without it, a second tap within those
seconds changed the task but not the widget.

A Spacer in a widget needs a width or a height. With only padding, Glance stretches it over the rest
of the widget and the rows under it go out of sight; `WidgetLayoutTest` lays Today and Habits out the
way a launcher does, with the text's real height, to catch that.

When a widget's rows cannot be read (the replica would not open, or a rule throws), it shows a plain
card with "Open GoalMaker to see this." instead of Android's "Can't load widget" box, and the error
goes to `files/crash.log` (`android/tools/pull-debug-files.ps1 -FilePattern '\.log$'`). An error
while Glance draws is written there too.

A debug build installs next to the release app as "GoalMaker Dev", with its own rows, and its
widgets are labelled "(Dev)" in the picker.

## Checking them on an emulator

Some widget bugs only show after R8, which a debug build skips. The `minified` build type is the dev
app (same id, local stack, the machine's debug key) shrunk by R8 with the release rules. It is not
debuggable, because R8 leaves most optimizations out of a debuggable build, so `run-as` cannot read
its `files/crash.log`; widget errors are in logcat too (tags `GoalMakerWidget` and
`GlanceAppWidget`). It is never published. `android/tools/check-widgets.ps1` builds it, installs it,
places every widget and saves what it sees:

```powershell
npx supabase start
& "$env:ANDROID_HOME\emulator\emulator.exe" -avd <your AVD> -no-snapshot-save -no-boot-anim
powershell -ExecutionPolicy Bypass -File android\tools\check-widgets.ps1 -Serial emulator-5554
```

Before the first run, sign the app in and give it rows: Settings > Developer > Sign in and sync,
then "Sign in as dev@goalmaker.test", and add tasks, habits (a check, a count, a limit and an
amount) and goals in the app or on the local stack. The app keeps its data between runs.

The script places each widget through `WidgetPinActivity`, a dev-build-only activity that asks the
launcher to place one (`adb shell am start -n com.goalmaker.app.debug/com.goalmaker.app.ui.widget.WidgetPinActivity --es kind TODAY`),
and confirms the launcher's sheet. It leaves in `.scratch/widgets/<time>/` (or `-Output`): a
screenshot per widget, the text and descriptions of the app's views on that screen (`<kind>.txt`,
which also lists other widgets on the same page), `logcat.txt`, and `dex-check.txt`, which reads the
APK with `dexdump` and fails the run when R8 merged widget classes or dropped a tap callback's
constructor. `-BuildType debug` checks the plain debug build and pulls its crash log, `-Apk` installs
a given APK, and `-Kinds TODAY,HABITS` places only some. Every run places new copies; uninstall the
app to clear them (and sign in again).

Then check by hand, with `phone.ps1 tap` or `adb shell input`: a tap on a row finishes the task or
checks the habit in, twice within a few seconds too; a change in the app and a sync from the PC show
up a second later; a long press resizes; a tap elsewhere opens the app, Goals or the quick-add box.
