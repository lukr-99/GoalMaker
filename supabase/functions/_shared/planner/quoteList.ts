import type { Db } from "../owner.ts";
import { cleanAuthor, cleanQuote, orderQuotes, type QuoteOrderItem } from "../rules/quotes.ts";
import { isUuid, PlannerError } from "./planner.ts";

/** A quote as the connector shows it: the rules' item with its words, author and who added it. */
export interface Quote extends QuoteOrderItem {
  text: string;
  author: string | null;
  madeBy: "owner" | "claude";
}

/** What a new quote or an edit says. Undefined leaves a field alone; null or blank clears the author. */
export interface QuoteFields {
  text?: string;
  author?: string | null;
}

const TIMESTAMP = `'YYYY-MM-DD"T"HH24:MI:SS.US"Z"'`;
const NO_WORDS = "A quote needs its words, and these are blank.";

/**
 * The owner's quotes (docs/quotes.md), read and changed through the owner's row security, the way the
 * apps' QuoteList does. Who added one comes from the actor header (stamp_task_maker), and every change
 * goes to the activity log, so undo works as it does for any other row.
 */
export class QuoteList {
  constructor(private readonly db: Db) {}

  /** Every quote that is not deleted, in the owner's order. */
  async all(): Promise<Quote[]> {
    const rows = await this.db`${this.columns()} where q.deleted_at is null`;
    return orderQuotes(rows.map(toQuote));
  }

  /** The quote with this id; it has to be the owner's and not deleted. */
  async quote(id: string): Promise<Quote> {
    if (!isUuid(id)) throw new PlannerError(`No quote with id ${id}.`);
    const rows = await this.db`${this.columns()} where q.id = ${id} and q.deleted_at is null`;
    if (rows.length === 0) throw new PlannerError(`No quote with id ${id}.`);
    return toQuote(rows[0]);
  }

  /** Adds a quote at the end of the owner's order. */
  async add(fields: QuoteFields): Promise<Quote> {
    const clean = cleanQuote(fields.text, fields.author);
    if (clean === null) throw new PlannerError(NO_WORDS);
    const [last] = await this.db`select max(position) as position from public.quotes where deleted_at is null`;
    const position = last?.position === null || last?.position === undefined ? 0 : Number(last.position) + 1;
    const id = crypto.randomUUID();
    await this.db`
      insert into public.quotes (id, text, author, position)
      values (${id}, ${clean.text}, ${clean.author}, ${position})`;
    return await this.quote(id);
  }

  /** Changes the words, the author or both, in one change so one undo takes it all back. */
  async update(id: string, fields: QuoteFields): Promise<Quote> {
    const quote = await this.quote(id);
    let text = quote.text;
    if (fields.text !== undefined) {
      const clean = cleanQuote(fields.text, null);
      if (clean === null) throw new PlannerError(NO_WORDS);
      text = clean.text;
    }
    const author = fields.author === undefined ? quote.author : cleanAuthor(fields.author);
    await this.db`update public.quotes set text = ${text}, author = ${author} where id = ${id}`;
    return await this.quote(id);
  }

  /** Deletes the quote softly; undo_change brings it back. */
  async delete(id: string): Promise<Quote> {
    const quote = await this.quote(id);
    await this.db`update public.quotes set deleted_at = now() where id = ${id}`;
    return quote;
  }

  private columns() {
    return this.db`
      select q.id::text, q.text, q.author, q.position, q.made_by,
             to_char(q.created_at at time zone 'UTC', ${this.db.unsafe(TIMESTAMP)}) as created_at
      from public.quotes q`;
  }
}

// deno-lint-ignore no-explicit-any
function toQuote(row: any): Quote {
  return {
    id: row.id,
    text: row.text,
    author: row.author,
    position: Number(row.position),
    madeBy: row.made_by,
    createdAt: row.created_at,
  };
}
