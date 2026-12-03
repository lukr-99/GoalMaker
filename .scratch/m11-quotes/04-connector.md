# M11-04: Quotes in the connector

**Status:** in progress · **Milestone:** M11 · **Needs:** M11-01

## Scope
- `get_quotes`, `add_quote`, `update_quote` and `delete_quote` (with undo through `undo_change`).
- The quick chat gets `add_quote` if it fits its tool list's cap; never the delete.
- `docs/connector.md` and `docs/assistant.md` list the tools.

## Acceptance criteria
- `deno task lint`, `deno task check`, `deno fmt --check` and the tool tests pass; `quotes_test.ts`
  runs `clean` and `order` from `quotes.json`.
