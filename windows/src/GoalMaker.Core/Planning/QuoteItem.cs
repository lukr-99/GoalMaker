namespace GoalMaker.Core.Planning;

/// <summary>
/// A quote (docs/quotes.md): words the owner keeps to motivate themselves, with who said them or
/// where they are from in <see cref="Author"/> when they like. <see cref="Position"/> is the owner's order.
/// </summary>
public sealed record QuoteItem(
    string Id,
    string Text,
    string? Author = null,
    double Position = 0,
    string CreatedAt = "",
    string MadeBy = ProjectRules.Owner,
    bool Deleted = false);
