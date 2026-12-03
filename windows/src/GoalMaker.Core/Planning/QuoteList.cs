using System.Text.Json.Nodes;
using GoalMaker.Core.Sync;

namespace GoalMaker.Core.Planning;

/// <summary>
/// The owner's quotes, read from the replica and changed through its outbox (docs/quotes.md). The
/// words and the author are cleaned by <see cref="QuoteRules.Clean"/> before every write. Every write
/// asks for a sync.
/// </summary>
public sealed class QuoteList
{
    private const string Table = "quotes";
    private readonly IReplica replica;
    private readonly NewRows rows;
    private readonly Action requestSync;

    public QuoteList(IReplica replica, NewRows rows, Action requestSync)
    {
        this.replica = replica;
        this.rows = rows;
        this.requestSync = requestSync;
        replica.Changed += (_, table) =>
        {
            if (table == Table)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <summary>Raised after every change to a quote.</summary>
    public event EventHandler? Changed;

    /// <summary>Every quote that isn't deleted, in the owner's order (<see cref="QuoteRules.Order"/>).</summary>
    public IReadOnlyList<QuoteItem> All() => QuoteRules.Order(Live().Select(ToItem));

    public QuoteItem? Get(string id) =>
        replica.Get(Table, id) is { } row && ToItem(row) is { Deleted: false } quote ? quote : null;

    /// <summary>Adds a quote after the others, made by the owner. Null when the words are blank or nobody is signed in.</summary>
    public QuoteItem? Add(QuoteDraft draft)
    {
        if (QuoteRules.Clean(draft.Text, draft.Author) is not { } clean)
        {
            return null;
        }

        var positions = Live().Select(row => Number(row["position"]) ?? 0).ToList();
        var values = Values(clean);
        values["position"] = positions.Count == 0 ? 0 : positions.Max() + 1;
        values["made_by"] = ProjectRules.Owner;
        if (rows.Create(Table, values) is not { } row)
        {
            return null;
        }

        Queue(row);
        return ToItem(row);
    }

    /// <summary>Changes a quote's words and author; false when it is gone or the words are blank.</summary>
    public bool Update(string id, QuoteDraft draft)
    {
        if (QuoteRules.Clean(draft.Text, draft.Author) is not { } clean || Living(id) is not { } row)
        {
            return false;
        }

        foreach (var (column, value) in Values(clean))
        {
            row[column] = value;
        }

        Queue(row);
        return true;
    }

    /// <summary>Moves a quote one place up (<paramref name="by"/> -1) or down (1); false at either end or when it is gone.</summary>
    public bool Move(string id, int by)
    {
        var ids = All().Select(quote => quote.Id).ToList();
        var from = ids.IndexOf(id);
        var to = from + by;
        if (from < 0 || by == 0 || to < 0 || to >= ids.Count)
        {
            return false;
        }

        ids.RemoveAt(from);
        ids.Insert(to, id);
        return Reorder(ids);
    }

    /// <summary>
    /// Puts the quotes in the order of <paramref name="ids"/>, numbering their positions from 0; only
    /// the rows whose position changes are written. A quote not named keeps its position.
    /// </summary>
    public bool Reorder(IReadOnlyList<string> ids)
    {
        var byId = Live().ToDictionary(row => (string?)row[SyncedTable.Id] ?? string.Empty, StringComparer.Ordinal);
        if (ids.Any(id => !byId.ContainsKey(id)))
        {
            return false;
        }

        for (var index = 0; index < ids.Count; index++)
        {
            var row = byId[ids[index]];
            if (Number(row["position"]) != index)
            {
                row["position"] = (double)index;
                replica.Queue(Table, row);
            }
        }

        requestSync();
        return true;
    }

    /// <summary>Deletes a quote (a tombstone, so the delete syncs and <see cref="Restore"/> can bring it back).</summary>
    public bool Delete(string id)
    {
        if (Living(id) is not { } row)
        {
            return false;
        }

        row[SyncedTable.DeletedAt] = rows.Timestamp();
        Queue(row);
        return true;
    }

    /// <summary>Brings a deleted quote back where it was, as the undo after a delete does.</summary>
    public bool Restore(string id)
    {
        if (replica.Get(Table, id) is not { } row || row[SyncedTable.DeletedAt] is null)
        {
            return false;
        }

        row[SyncedTable.DeletedAt] = null;
        Queue(row);
        return true;
    }

    private static Dictionary<string, JsonNode?> Values(QuoteDraft draft) => new()
    {
        ["text"] = draft.Text,
        ["author"] = draft.Author,
    };

    private static QuoteItem ToItem(JsonObject row) => new(
        (string?)row[SyncedTable.Id] ?? string.Empty,
        (string?)row["text"] ?? string.Empty,
        Author: (string?)row["author"],
        Position: Number(row["position"]) ?? 0,
        CreatedAt: (string?)row[SyncedTable.CreatedAt] ?? string.Empty,
        MadeBy: (string?)row["made_by"] ?? ProjectRules.Owner,
        Deleted: row[SyncedTable.DeletedAt] is not null);

    private static double? Number(JsonNode? node) => node is JsonValue value
        ? value.TryGetValue<double>(out var number) ? number
            : value.TryGetValue<long>(out var whole) ? whole
            : value.TryGetValue<int>(out var small) ? small
            : null
        : null;

    private IEnumerable<JsonObject> Live() => replica.All(Table).Where(row => row[SyncedTable.DeletedAt] is null);

    private JsonObject? Living(string id) =>
        replica.Get(Table, id) is { } row && row[SyncedTable.DeletedAt] is null ? row : null;

    private void Queue(JsonObject row)
    {
        replica.Queue(Table, row);
        requestSync();
    }
}
