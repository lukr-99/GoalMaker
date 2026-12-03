/**
 * Quotes (docs/quotes.md, contracts/vectors/quotes.json): what a form or a tool keeps of a quote's
 * words and author, the owner's order, and whether two quotes say the same words.
 */
export const MAX_QUOTE_TEXT = 400;
export const MAX_QUOTE_AUTHOR = 200;

/** A quote's words and author as they are written. */
export interface CleanQuote {
  text: string;
  author: string | null;
}

export interface QuoteOrderItem {
  id: string;
  position: number;
  createdAt: string;
}

/**
 * The words and author trimmed at the ends, the words cut to 400 characters and the author to 200; null
 * when the words are blank. A blank author is none. Line breaks inside the words stay.
 */
export function cleanQuote(text: string | null | undefined, author: string | null | undefined): CleanQuote | null {
  const words = cut((text ?? "").trim(), MAX_QUOTE_TEXT);
  if (words.length === 0) return null;
  return { text: words, author: cleanAuthor(author) };
}

/** An author trimmed and cut to 200 characters; blank is none. */
export function cleanAuthor(author: string | null | undefined): string | null {
  const trimmed = (author ?? "").trim();
  return trimmed.length === 0 ? null : cut(trimmed, MAX_QUOTE_AUTHOR);
}

/** By position, then when they were made, then id. */
export function orderQuotes<T extends QuoteOrderItem>(quotes: readonly T[]): T[] {
  return [...quotes].sort((a, b) =>
    a.position - b.position || compareInstants(a.createdAt, b.createdAt) || compareText(a.id, b.id)
  );
}

/** Whether two quotes say the same words: letter case aside, and every run of spaces counted as one. */
export function sameWords(a: string, b: string): boolean {
  return folded(a) === folded(b);
}

function folded(text: string): string {
  return (cleanQuote(text, null)?.text ?? "").replace(/\s+/g, " ").toLowerCase();
}

/** The first `length` characters, without leaving half of a surrogate pair at the end. */
function cut(text: string, length: number): string {
  if (text.length <= length) return text;
  const head = text.slice(0, length);
  const last = head.charCodeAt(head.length - 1);
  return last >= 0xd800 && last <= 0xdbff ? head.slice(0, -1) : head;
}

function compareInstants(a: string, b: string): number {
  return Date.parse(a) - Date.parse(b);
}

function compareText(a: string, b: string): number {
  return a < b ? -1 : a > b ? 1 : 0;
}
