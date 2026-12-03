# Quotes

> GM-125, M11 (`.scratch/m11-quotes/`). The data (M11-01), the place on both apps (M11-02, M11-03),
> the Motivation widget picking a quote with the one-time copy of its old words (M11-02) and the
> connector tools (M11-04).

A **quote** is a line of words the owner keeps to motivate themselves ("Free time is not wasted
time"), with who said it or where it is from if they like. The Quotes place lists them on the phone
and the PC, and the phone's [Motivation widget](widgets.md#motivation) shows the one picked for it.

## Why quotes are their own list

Before GM-125 the Motivation widget kept its words in its own setup, on the phone only, keyed by the
widget's id. They never synced, were not in the backup, and went for good when the widget was taken
off the home screen. To show the same words again, the owner had to type them again.

Quotes now live in the owner's account like every other list: synced, in the backup, with undo and
the activity log. The widget points at a quote and keeps a copy of its words, so it still shows
something if the quote is deleted or the phone is signed out.

## A quote

| Field | Notes |
|---|---|
| text | Required, 1 to 400 characters (the widget's old limit). Line breaks are kept |
| author | Optional, up to 200 characters: who said it or where it is from |
| position | The owner's order, set with Move up and Move down |
| made by | Owner or Claude, like tasks |

`quotes` is a synced table (Supabase migration 0031, replica migration 0023) with the usual row
security, tombstones, activity log and undo, and it is in the backup after `events`.

Before writing, an app or the connector cleans the fields (`clean` in
[`contracts/vectors/quotes.json`](../contracts/vectors/quotes.json)): both are trimmed, blank words are
refused, a blank author is none, and longer text is cut to the limit. Quotes are listed by position,
then when they were made, then id (`order`).

## The Quotes place

A place after Life goals (`contracts/vectors/navigation.json`), in Places and pinnable on both apps.

- Each quote is a card with its words in large type and the author under them.
- New quote opens a small form: the words (several lines) and the author.
- A card's menu edits, moves up, moves down or deletes. Delete asks first and can be undone.
- With no quotes yet, the place says how to add one and that the widget can show it.

## The Motivation widget

The widget's configure screen shows **Quote** or **Goals**, as before (Quote was "My own words").

- **Quote** lists the saved quotes to pick one, and has a New quote field. A new quote typed there is
  added to the Quotes list on Save, so it is never kept only in the widget.
- The widget stores the picked quote's id and a copy of its words (`MotivationStore`). It draws the
  quote's current words and author from the replica, so an edit on the PC reaches the widget with the
  next sync. If the quote is gone (deleted, or the phone is signed out), it draws the copy.
- A tap on a quote widget opens the configure screen, as before.

## Keeping the words the widgets already had

The first time the updated app starts signed in, `MotivationQuotes.copyOld` reads every Motivation
widget's setup on the phone. For each one in Quote mode with words but no quote id:

1. if a quote with the same words is there already (`same`: letter case and spaces aside), the widget
   points at it;
2. otherwise the words are added as a new quote, made by the owner;
3. the widget's setup gets that quote's id, and keeps its copy of the words.

Before matching, the phone syncs once, so a quote already made on the PC is found rather than added
again; offline it copies anyway, as the new quotes wait safely in the outbox. Words typed in the
configure screen that match a quote point at it too.

It runs at every start and after every sign-in, and does nothing once each widget has a quote id, so a
phone signed out at the update copies the words when it signs in. The widget's own setup is never
removed by the copy: if anything fails, the words are still where they were.

Removing a widget forgets its setup, as its words are a quote by then. If they are not yet (the phone
was signed out), the setup stays until the copy has made them one.

## Claude

The connector has `get_quotes`, `add_quote`, `update_quote` and `delete_quote`
([connector](connector.md)); a delete can be undone with `undo_change`. The quick chat does not have
them yet: its tool list is at its size cap ([assistant](assistant.md)).
