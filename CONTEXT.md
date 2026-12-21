# GoalMaker

GoalMaker plans days and keeps goals alive across an Android phone and a Windows PC, with Claude as
an optional helper through a connector.

## Language

**Goal**:
An outcome to reach within one period, measured by a progress mode.
_Avoid_: Objective, target (target is a goal's number)

**Horizon**:
The period length a goal belongs to: year, month, week or day.
_Avoid_: Level, scope, timeframe

**Goal cascade**:
Goals linked child to parent across horizons, each parent in a longer horizon than its child. In UI
copy a child goal **feeds** its parent.
_Avoid_: Hierarchy, tree, serves (in UI copy)

**Pace**:
Where a goal stands against how much of its period is gone: behind (it "needs you"), on track, hit
or dropped.
_Avoid_: Status (that is open, done or dropped)

**Chain**:
A picked goal, every goal it feeds up the cascade and every goal that feeds it, lit together on the
Goals page.

**Progress mode**:
How a goal measures progress: done/not done, linked tasks, or a number with a target.

**Task**:
A concrete action that can be ticked off, with an optional planned day, deadline, reminders and
repeat rule.
_Avoid_: Todo, item (when a task is meant)

**Planned day**:
The day a task is meant to be done; it decides whether the task shows in Today.
_Avoid_: Do date, scheduled date

**Deadline**:
The date a task must be done by, independent of its planned day.
_Avoid_: Due date (in UI copy)

**Top priority**:
A flag on the few tasks picked as most important for a day, usually during Plan tomorrow.

**Step**:
One line of a task's checklist. Steps are not tasks.
_Avoid_: Subtask

**Inbox**:
The list of tasks with no planned day and no area, where captures wait to be sorted.

**Area**:
A colored life area (Health, School, Work, Personal, ...) that goals, tasks, habits and projects
belong to.
_Avoid_: Category, list

**Tag**:
A free label on any item, used to group across areas.

**Habit**:
A repeating behavior with a cadence and a measure, tracked by check-ins and streaks.
_Avoid_: Routine, recurring goal

**Cadence**:
How often a habit is due: daily, chosen weekdays, N per week or N per month.

**Measure**:
What a habit check-in records: a check, a count with a target, or an amount with a unit.

**Check-in**:
One recorded value for a habit on a date, or a skip.

**Streak**:
The number of consecutive periods in which a habit was met; skipped and paused periods neither count
nor break it.

**Project**:
A code project with a board of project items, an optional repository link and milestones.

**Project item**:
A task inside a project, typed as Task, Idea or Bug, placed in a board column.

**Board column**:
Backlog, To do, Doing or Done.

**Milestone**:
A named group of project items inside one project.

**Made by**:
Who made a task, the owner or Claude, set once when it is made. A board's Made by switch shows
everyone's items, only the owner's, or only Claude's.

**Reminder**:
A notification for a task or a ritual at a time, fired on every device and settled everywhere once
handled.

**Quiet hours**:
The daily window in which ordinary reminders are held back; important reminders pass.

**Ritual**:
A guided flow at a set time: Plan tomorrow, Weekly review or Monthly review.

**Plan tomorrow**:
The evening ritual that settles today's unfinished tasks and plans tomorrow.

**Review**:
A weekly, monthly or yearly ritual that looks back, reflects and sets the next period's goals.

**Reflection**:
A saved answer to a review prompt.

**Prompt library**:
The versioned set of reflection prompts that reviews draw from.

**Letter**:
The text a Claude routine writes about a finished week or month, stored as that review's summary and
read as the first step of the review.
_Avoid_: Report, newsletter

**Review digest**:
Everything about one review period in one answer, which the connector hands to the routine that
writes the Letter.

**Day rollover**:
The hour (04:00 by default) at which "today" becomes the next day.

**Composer**:
The input bar at the bottom of Today, Tomorrow, the Inbox, Wants, Habits and Goals for quick-add
shortcuts and `/` commands. Its round button is a plus that opens the page's full form while the line
is empty, and the send arrow once something is typed. Also called the bottom bar.
_Avoid_: Search bar, command palette

**Quick chat**:
The composer's second mode: the owner's words go to a model that answers and acts through the
connector's tools, except the ones that delete. A change it makes is the owner's.
_Avoid_: Assistant (in copy), AI mode, bot

**Shortcut**:
A composer token that sets a field: date words, times, `#tag`, `@Area`, `!`, `?`, `+Project`.

**Want**:
Something the owner would like to buy, with the reason, that waits out a cooldown before it is
decided.
_Avoid_: Wish, purchase (before it is bought)

**Cooldown**:
The days a want waits before it can be decided, set by its price unless the owner picks them.

**Ready**:
A want whose cooldown has passed and that is not decided yet.

**Decision**:
What became of a want: bought or dropped, with the day and an optional note.

**Life goal**:
Something the owner wants in their life in the long run, with why it matters, an optional by date and
pictures. It stands outside the goal cascade: it has no horizon, period or pace.
_Avoid_: Dream, bucket list, vision

**Why**:
The reason a life goal matters, written by the owner and shown by the why reminder.

**Why reminder**:
A notification now and then (weekly by default) that shows one open life goal with its why and
picture.

**Quote**:
Words the owner keeps to motivate themselves, with an optional author; the Motivation widget shows
one.
_Avoid_: Saying, motto, own words (in copy, now that they are a list)

**Day Dial**:
The place that shows Today or Tomorrow as a 24-hour ring, with tasks that have a time as arcs.
_Avoid_: Clock, timeline, wheel

**Length**:
How long a task takes, in minutes; optional.
_Avoid_: Estimate, duration (in UI copy)

**Tally**:
Where the owner's time actually went on the phone and the PC, as daily minutes per category.
_Avoid_: Screen time, tracking (in UI copy)

**Tally category**:
A named kind of time (Coding, Video, Study, ...) that Tally sorts apps and windows into.

**Tally rule**:
A pattern on an app, a window title or a folder that puts time into a Tally category or a project.

**Place**:
One of the app's top-level screens the navigation leads to (Today, Habits, Projects, Wants, ...).
_Avoid_: Tab, page (when the navigation target is meant)

**Pin**:
A place the owner put in the phone's bottom bar (four at most) or the Windows sidebar's Pinned group;
each device keeps its own.

**Places hub**:
A page of live tiles, one per place, where pins are edited: the phone's fifth tab, and on the PC the
page All places opens.
_Avoid_: More, menu

**Connector**:
The remote MCP server through which Claude apps read and change GoalMaker data.
_Avoid_: Integration, plugin, bot

**Connector link**:
The secret URL that authorizes the connector in v1; stored only as a hash.

**Activity log**:
The record of every change with its actor (owner, Claude, system), used for undo.

**Replica**:
A device's local copy of the owner's data, kept current by sync.
_Avoid_: Cache (when the full offline copy is meant)

**Outbox**:
The queue of local changes waiting to be pushed to Supabase.

**Tombstone**:
A deleted row kept with `deleted_at` so the deletion reaches other devices.

**Update channel**:
The latest published GitHub Release, holding the release artifacts and the signed release manifest
(ADR 0010).

**Release manifest**:
The signed JSON file describing the latest release and its artifacts' sizes and hashes.
