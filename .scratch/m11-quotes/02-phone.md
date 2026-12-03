# M11-02: Quotes on the phone

**Status:** built, waiting for review · **Milestone:** M11 · **Needs:** M11-01

## Scope
- The Quotes place after Life goals, in Places and pinnable: cards with the words and the author, a
  New quote form, a menu to edit, move up, move down and delete (asks first, with undo). An empty
  state that says the widget can show a quote.
- The Motivation widget's configure screen: Quote or Goals. Quote lists the saved quotes to pick one,
  and a New quote field that is added to the list on Save. `MotivationStore` keeps the quote id and a
  copy of the words. The widget draws the quote's current words and author, or the copy when the quote
  is gone.
- `MotivationQuotes.copyOld`: at every start and after sign-in, each widget in Quote mode with words
  and no quote id points at a quote with the same words, or a new one made by the owner. The widget's
  own words are never removed.
- The activity screens name quote changes.

## Acceptance criteria
- Unit tests: the copy (new words, words already a quote, two widgets with the same words, a widget
  already copied, Goals widgets left alone, signed out does nothing), the store reading a setup written
  by 1.18 (no quote id), the widget content picking the quote or the copy, the list on a real replica.

## Check
- Emulator: place a Motivation widget with words on 1.18, update to this build, open Quotes and see
  the words there; the widget still shows them. Then `android/tools/check-widgets.ps1`.

## Result

2026-12-03.

- `QuoteRules` (clean, order, same, and a cut that never splits a two-part character), `QuoteList`, and
  the Quotes place under `ui/quotes/`: cards, the form, Edit, Move up, Move down, Delete that asks
  first with Undo, an empty state, and a Places tile.
- The widget: Quote or Goals, a list of saved quotes to pick from and a New quote field; the setup keeps
  the quote id (`<id>.quote`) and a copy of the words; the widget draws the live quote with its author,
  or the copy. `quotes` is in `WidgetData.TABLES`, so an edit on the PC redraws it.
- `MotivationQuotes.copyOld` over the `MotivationSetups` port, run from `AppGraph` at start and after
  sign-in, after one sync. A removed widget whose words are not a quote yet keeps its setup until they
  are.
- **Checked:** 929 unit tests and lint pass on Linux. **Not checked:** the emulator steps; no emulator
  with acceleration here.
