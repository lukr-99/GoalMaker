-- 0023: quotes (Supabase migration 0031, docs/quotes.md).
--
-- The columns are laxer than the server's, like the rest of the replica: the server checks that the
-- words are not blank and the lengths of the words and the author.

CREATE TABLE quotes (
    id TEXT NOT NULL PRIMARY KEY,
    owner_id TEXT NOT NULL,
    text TEXT NOT NULL,
    author TEXT,
    position REAL NOT NULL DEFAULT 0,
    made_by TEXT DEFAULT 'owner' CHECK (made_by IS NULL OR made_by IN ('owner', 'claude')),
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TEXT
);
