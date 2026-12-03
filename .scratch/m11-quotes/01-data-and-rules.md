# M11-01: Quotes: data and rules

**Status:** built, waiting for review · **Milestone:** M11

## Scope
- Supabase migration 0031: `quotes` (text 1 to 400 characters, not blank; author up to 200; position;
  made by) with the usual synced columns, row security, the activity log trigger, undo, the purge,
  grants and the Realtime publication.
- Replica migration 0023 and the table in `contracts/schemas/synced-tables.json`; the backup carries
  it after `events`.
- `contracts/vectors/quotes.json`: `clean`, `order` and `same` (phone only). `activity.json` gets
  quote cases (subject is the words); `navigation.json` gets the `quotes` place after `life-goals`.
- `QuoteRules` and `QuoteList` in Kotlin and C#, `rules/quotes.ts` for the connector.

## Acceptance criteria
- pgTAP: owner can, stranger can't, anonymous can't; blank words and over-long fields are refused.
  The migration harness passes in full and as 0030 to 0031 with fixtures; `tools/check_synced_tables.py`
  passes.
- Every `quotes.json` case passes in Kotlin, C# and (for `clean` and `order`) TypeScript.
- A backup round trip keeps quotes.
