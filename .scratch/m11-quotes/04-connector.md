# M11-04: Quotes in the connector

**Status:** built, waiting for review · **Milestone:** M11 · **Needs:** M11-01

## Scope
- `get_quotes`, `add_quote`, `update_quote` and `delete_quote` (with undo through `undo_change`).
- The quick chat gets `add_quote` if it fits its tool list's cap; never the delete.
- `docs/connector.md` and `docs/assistant.md` list the tools.

## Acceptance criteria
- `deno task lint`, `deno task check`, `deno fmt --check` and the tool tests pass; `quotes_test.ts`
  runs `clean` and `order` from `quotes.json`.

## Result

2026-12-03.

- `rules/quotes.ts` (clean, order, same) with `quotes_test.ts` on every group of `quotes.json`;
  `planner/quoteList.ts`; `tools/quoteTools.ts` with `get_quotes`, `add_quote`, `update_quote` and
  `delete_quote` (only the delete is destructive). `get_activity` names a quote by its words on one
  line.
- **Changed from the plan:** the quick chat got none of them. Its tool list is at 15,989 of 16,000
  characters and `add_quote` alone needs 431.
- **Checked:** lint, types, format and 198 tests pass. The endpoint test could not run here
  (`supabase functions serve` can't reach npm through this machine's proxy); the same steps ran as a
  script against the local stack as the owner: add, clean, refuse blank, stranger can't see, delete
  and undo. CI runs the endpoint test.
