# M11: Quotes

The owner's own motivational quotes in one synced list, viewable in a Quotes place on both apps and
picked by the phone's Motivation widget ([docs/quotes.md](../../docs/quotes.md), spec stories 124 to
127). From the board item GM-125 "Motivational quotes of my own saved and viewable in a new GM tab and
choosable when creating a widget again" (GoalMaker: f25dc524-1670-41a8-9d48-cebea433bf44).

## Issues

1. [01-data-and-rules.md](01-data-and-rules.md): the table, the vectors, the lists.
2. [02-phone.md](02-phone.md): the Quotes place, the widget's picker and the one-time copy of its words.
3. [03-pc.md](03-pc.md): the Quotes page on Windows.
4. [04-connector.md](04-connector.md): the connector tools.

## Decisions (owner, 2026-12-03)

- **Nothing the widgets show may be lost by the update.** The owner asked that the words their
  widgets already show are saved too, so an update can't lose them. The phone copies them into the
  list once and never removes the widget's own copy.

## Decisions (made while designing, 2026-12-03; easy to change)

- **A quote is its words and an optional author.** No area, tags or status: a quote is kept or
  deleted.
- **The place is called Quotes** and sits after Life goals. The owner said "tab"; in GoalMaker a
  top-level screen is a place, pinnable like the others.
- **The widget keeps a copy of the words**, so a deleted quote or a signed-out phone still shows
  something.
- **Same words, no repeat:** the copy matches letter case and spaces aside, so two widgets with the
  same words make one quote.

## Not in M11

- A widget that shows a different quote each day.
- Showing a quote on Today or in the why reminder.
- Quotes with pictures, or importing a list from a file.
