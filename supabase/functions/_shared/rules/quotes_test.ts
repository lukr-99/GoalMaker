// contracts/vectors/quotes.json, the same file the Kotlin and C# tests read.
import { assertEquals } from "jsr:@std/assert@1.0.13";
import { cleanQuote, MAX_QUOTE_AUTHOR, MAX_QUOTE_TEXT, orderQuotes, type QuoteOrderItem, sameWords } from "./quotes.ts";

// deno-lint-ignore no-explicit-any
type Json = any;

const file: Json = JSON.parse(
  await Deno.readTextFile(new URL("../../../../contracts/vectors/quotes.json", import.meta.url)),
);

Deno.test("quotes.json: the limits", () => {
  assertEquals({ text: MAX_QUOTE_TEXT, author: MAX_QUOTE_AUTHOR }, file.limits);
});

Deno.test("quotes.json: clean", () => {
  for (const c of file.clean) {
    assertEquals(cleanQuote(c.text, c.author), c.expect, c.name);
  }
});

Deno.test("quotes.json: order", () => {
  for (const c of file.order) {
    const quotes = c.quotes as QuoteOrderItem[];
    assertEquals(orderQuotes(quotes).map((quote) => quote.id), c.expect, c.name);
  }
});

Deno.test("quotes.json: same", () => {
  for (const c of file.same) {
    assertEquals(sameWords(c.a, c.b), c.expect, c.name);
  }
});

Deno.test("a cut never leaves half of an emoji", () => {
  const text = "a".repeat(MAX_QUOTE_TEXT - 1) + "😀";
  assertEquals(cleanQuote(text, null)?.text, "a".repeat(MAX_QUOTE_TEXT - 1));
});
