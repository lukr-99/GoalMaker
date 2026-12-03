// The quotes tools (docs/quotes.md): the order comes from rules/quotes.ts (contracts/vectors/quotes.json).
// The planner is a stub that keeps what it was asked to save.
import { assert, assertEquals, assertRejects, assertStringIncludes } from "jsr:@std/assert@1.0.13";
import type { Quote, QuoteFields } from "../planner/quoteList.ts";
import { type Planner, PlannerError } from "../planner/planner.ts";
import { orderQuotes } from "../rules/quotes.ts";
import { quoteLine } from "./format.ts";
import { quoteTools } from "./quoteTools.ts";
import { tools } from "./tools.ts";

const ID = "00000000-0000-4000-8000-000000000001";

function quote(fields: Partial<Quote>): Quote {
  return {
    id: ID,
    text: "Free time is not wasted time",
    author: null,
    position: 0,
    madeBy: "owner",
    createdAt: "2026-12-01T10:00:00.000000Z",
    ...fields,
  };
}

function stub(quotes: Quote[]) {
  const saved: { add?: QuoteFields; update?: QuoteFields; deleted?: string } = {};
  const find = (id: string) => {
    const found = quotes.find((one) => one.id === id);
    return found ? Promise.resolve(found) : Promise.reject(new PlannerError(`No quote with id ${id}.`));
  };
  const planner = {
    quotes: () => ({
      all: () => Promise.resolve(orderQuotes(quotes)),
      quote: find,
      add: (fields: QuoteFields) => {
        saved.add = fields;
        return Promise.resolve(quote({ text: fields.text, author: fields.author ?? null, madeBy: "claude" }));
      },
      update: async (id: string, fields: QuoteFields) => {
        saved.update = fields;
        const found = await find(id);
        return { ...found, text: fields.text ?? found.text, author: fields.author === "" ? null : found.author };
      },
      delete: async (id: string) => {
        saved.deleted = id;
        return await find(id);
      },
    }),
  };
  return { planner: planner as unknown as Planner, saved };
}

function tool(name: string) {
  return quoteTools.find((one) => one.name === name)!;
}

Deno.test("a quote's line carries its words, author, maker and id", () => {
  assertEquals(
    quoteLine(quote({ author: "A friend", madeBy: "claude" })),
    `- "Free time is not wasted time" · A friend · by Claude (quote id ${ID})`,
  );
  assertEquals(quoteLine(quote({})), `- "Free time is not wasted time" (quote id ${ID})`);
  assertEquals(quoteLine(quote({ text: "Line one\nLine two" })), `- "Line one\n  Line two" (quote id ${ID})`);
});

Deno.test("get_quotes lists the quotes in the owner's order", async () => {
  const { planner } = stub([
    quote({ id: "b", text: "Second", position: 1 }),
    quote({ id: "a", text: "First", position: 0, author: "Seneca" }),
  ]);
  assertEquals(
    await tool("get_quotes").run(planner, {}),
    ['- "First" · Seneca (quote id a)', '- "Second" (quote id b)'].join("\n"),
  );
  const none = await tool("get_quotes").run(stub([]).planner, {});
  assertStringIncludes(none, "There are no quotes yet");
  assertStringIncludes(none, "Motivation widget");
});

Deno.test("add_quote saves the words and the author", async () => {
  const { planner, saved } = stub([]);
  const text = await tool("add_quote").run(planner, { text: "Keep going", author: "Me" });
  assertEquals(saved.add, { text: "Keep going", author: "Me" });
  assertEquals(text, `Added:\n- "Keep going" · Me · by Claude (quote id ${ID})`);
});

Deno.test("update_quote changes what it is given and needs something to change", async () => {
  const { planner, saved } = stub([quote({ author: "A friend" })]);
  const cleared = await tool("update_quote").run(planner, { id: ID, author: "" });
  assertEquals(saved.update, { text: undefined, author: "" });
  assertEquals(cleared, `Updated:\n- "Free time is not wasted time" (quote id ${ID})`);
  await tool("update_quote").run(planner, { id: ID, text: "New words" });
  assertEquals(saved.update, { text: "New words", author: undefined });
  await assertRejects(() => tool("update_quote").run(planner, { id: ID }), PlannerError, "Say what to change");
});

Deno.test("delete_quote names the quote it deleted on one line", async () => {
  const { planner, saved } = stub([quote({ text: "Line one\nLine two" })]);
  assertEquals(await tool("delete_quote").run(planner, { id: ID }), 'Deleted the quote "Line one Line two".');
  assertEquals(saved.deleted, ID);
});

Deno.test("get_activity names a quote by its words, on one line", async () => {
  const planner = {
    changes: () =>
      Promise.resolve([{
        id: "7",
        entity: "quotes",
        entityId: ID,
        action: "delete",
        actor: "claude",
        via: null,
        at: "2026-12-03T10:00:00.000000Z",
        undone: false,
        label: "Line one\nLine two",
      }]),
  } as unknown as Planner;
  const activity = tools.find((one) => one.name === "get_activity")!;
  assertEquals(
    await activity.run(planner, {}),
    "Recent changes, newest first:\n" +
      `- delete quotes "Line one Line two", by Claude at 2026-12-03T10:00:00.000000Z (change id 7, row ${ID})`,
  );
});

Deno.test("only delete_quote is destructive, and the descriptions name the Motivation widget", () => {
  assertEquals(quoteTools.map((one) => one.name), ["get_quotes", "add_quote", "update_quote", "delete_quote"]);
  assertEquals(quoteTools.filter((one) => one.destructive).map((one) => one.name), ["delete_quote"]);
  assert(tool("get_quotes").readOnly);
  assertStringIncludes(tool("get_quotes").description, "Motivation widget");
  assertStringIncludes(tool("add_quote").description, "Motivation widget");
});
