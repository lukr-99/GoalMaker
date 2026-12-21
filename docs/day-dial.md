# The Day Dial

A 24-hour ring that shows Today or Tomorrow. It is a place of its own beside Today, on the same
tasks, habits, events, themes, sync and undo. The shared rules below are pinned by
[`contracts/vectors/dial.json`](../contracts/vectors/dial.json) and run by both apps; lengths typed
in the composer are in [`composer.json`](../contracts/vectors/composer.json) ([composer](composer.md)).

## What is on the face

A face is one planning day: today or tomorrow ([lists](lists.md)).

| Thing | Where | Rule |
|---|---|---|
| Block | arc on the outer ring | a task planned on the face's day with a time, open or done |
| Tray | list beside (PC) or below (phone) the ring | the day's open tasks without a time; on today also the overdue ones, marked |
| Habit mark | inner ring | a habit on Today that has a reminder time, at that time. Habits without one are only in the habit buttons |
| Event | a line by the ring | events are whole days ([calendar](calendar.md)), so they are never arcs |

A task's **length** is `tasks.duration_minutes`, 5 to 1440, or nothing. A task with no length is
drawn and counted as 30 minutes; the 30 is never saved.

## Time on the ring

- The **day minute** counts from the planning date's midnight and lies in the 1440 minutes from the
  day's start hour: with a 04:00 start, 01:30 is 1530. `planned_time` stays a clock time.
- Noon is at the top, midnight at the bottom, clockwise. The **seam** at the day's start hour is
  where the day ends.
- Snapping is to 5 or 15 minutes (a setting on the device, 15 by default), halves going up.
- A block stays inside the day: a start is held between the day's start and its end less the length.

## Wake and bed

Two times on each device (07:00 and 23:00 by default), like quiet hours. A bed time earlier than the
day's start hour means after midnight. They shade the ring and feed the over and free line; they
never stop anything being planned there.

## Over and free

What still has to fit, against the time left. `from` is now on today and the wake time on tomorrow.
`now` is the later of `from` and wake; `room` is bed less `now`, never below zero.

- An open untimed task adds its length.
- An open block adds the part of it after `now`.
- An open block whose time has **passed** does not count. It is counted apart, as "waiting", so a
  late evening never reads hours over for things that are behind you.
- Done tasks and overdue tasks of earlier days add nothing.

`over` is load less room: "2 h 10 min over" or "1 h free".

**Booked twice** is the time two or more open blocks cover, merged and added up.

## Making room

The block in the hand stays where the hand put it. Open blocks in its way step aside to the side
their middle is on, push their own neighbours on, and jump over done blocks. One with no room left
before the wake time or the day's end stays where it was, and shows as booked twice. It can be switched off (a
setting on the device). One undo puts every moved block back.

## Lanes and labels

Blocks that overlap share the band in lanes: by start, then the longer first, then id; each takes
the first free lane.

## Gestures

| Do | PC | Phone |
|---|---|---|
| Schedule an untimed task | drag it onto the ring | hold and drag it, or tap it and then tap the ring |
| Move a block | drag the arc | hold the arc, then drag |
| Change its length | drag either end | drag an end of the picked arc |
| Send to the other day | drag or flick past the edge | drop on **Tomorrow**, or the card's button |
| Make it untimed | drop on the middle or the tray | drop on **No time**, or the card's button |
| Complete | hold the arc or its box, **then let go** | hold the card's Done button, then let go |
| Preview another time | drag the hand | drag the hand |

A hold completes only when it is let go without having moved, so a long press that turns into a drag
is a drag. Screen readers and the keyboard complete at once with a normal press. The `release` group
of the vectors says what a drag or hold ends in.

On the PC the arc is focusable in time order: arrows move by one step, Shift+arrows move the end,
Alt+arrows move the start, Enter opens the task, Space completes, T sends it to the other day, U
makes it untimed, Delete drops it, Ctrl+Z undoes. On the phone every block is also a row under the
ring with the same actions as TalkBack actions.

## The hand and the light

On today the hand points at now. Dragging it previews another time: the light, the past shading and
the over line follow, and nothing is saved. Home (or letting the preview go) returns to now. The
light is a wash over the background whose colour follows the hour; its strength is cut down until
every text colour keeps 4.5:1 on every surface under it.

## Plan tomorrow

Tomorrow's face has a **Plan tomorrow** button that opens the ritual ([plan tomorrow](plan-tomorrow.md)).

## Undo

Every change from the dial can be undone, one press: move, resize, schedule, untime, send away,
complete, drop, top priority, a new length and a habit check-in. A move puts back the time, day,
length and move count exactly as they were.

## Reduced motion

Blocks jump to their places instead of springing, and there is no burst.
