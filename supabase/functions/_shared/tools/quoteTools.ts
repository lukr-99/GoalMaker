import { z } from "../deps.ts";
import type { QuoteFields } from "../planner/quoteList.ts";
import { PlannerError } from "../planner/planner.ts";
import * as format from "./format.ts";
import type { Tool } from "./tools.ts";

const quoteId = z.string().describe("The quote's id, from get_quotes.");

/**
 * The quotes tools (spec, stories 124 to 127; docs/quotes.md). The words are cleaned with the rules in
 * rules/quotes.ts (contracts/vectors/quotes.json) before they are written, and undo_change takes any
 * change back.
 */
export const quoteTools: Tool[] = [
  {
    name: "get_quotes",
    title: "Quotes",
    description:
      "The owner's quotes: words they keep to motivate themselves, like Free time is not wasted time, with who " +
      "said them if the owner gave that. In the owner's order, each with its id, its author and who added it. The " +
      "phone's Motivation widget can show one of them.",
    input: {},
    readOnly: true,
    destructive: false,
    run: async (planner) => {
      const quotes = await planner.quotes().all();
      if (quotes.length === 0) {
        return "There are no quotes yet. add_quote saves one, and the phone's Motivation widget can show it.";
      }
      return quotes.map(format.quoteLine).join("\n");
    },
  },
  {
    name: "add_quote",
    title: "Add a quote",
    description:
      "Saves words the owner wants to keep to motivate themselves, with who said them or where they are from if " +
      "the owner says. It goes at the end of the owner's quotes, and the phone's Motivation widget can show it. " +
      "Keep the owner's own words; do not make up an author.",
    input: {
      text: z.string().describe("The words, up to 400 characters. Line breaks are kept."),
      author: z.string().optional().describe("Who said it or where it is from, up to 200 characters."),
    },
    readOnly: false,
    destructive: false,
    run: async (planner, args) => {
      const quote = await planner.quotes().add({ text: args.text, author: args.author });
      return ["Added:", format.quoteLine(quote)].join("\n");
    },
  },
  {
    name: "update_quote",
    title: "Edit a quote",
    description:
      "Changes a quote's words, its author or both. What is left out stays as it was, and an empty author clears " +
      "it. A Motivation widget showing the quote shows the new words after the phone's next sync.",
    input: {
      id: quoteId,
      text: z.string().optional().describe("The new words, up to 400 characters."),
      author: z.string().optional().describe("The new author, or empty to clear it."),
    },
    readOnly: false,
    destructive: false,
    run: async (planner, args) => {
      const fields: QuoteFields = { text: args.text, author: args.author };
      if (Object.values(fields).every((value) => value === undefined)) {
        throw new PlannerError("Say what to change: text or author.");
      }
      const quote = await planner.quotes().update(args.id, fields);
      return ["Updated:", format.quoteLine(quote)].join("\n");
    },
  },
  {
    name: "delete_quote",
    title: "Delete a quote",
    description:
      "Deletes a quote; ask the owner first. undo_change brings it back. A Motivation widget that showed it keeps " +
      "showing its words until the owner picks another quote.",
    input: { id: quoteId },
    readOnly: false,
    destructive: true,
    run: async (planner, args) => {
      const quote = await planner.quotes().delete(args.id);
      return `Deleted the quote "${quote.text.replace(/\s+/g, " ")}".`;
    },
  },
];
