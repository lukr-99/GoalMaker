namespace GoalMaker.Core.Planning;

/// <summary>What the owner types for a quote (docs/quotes.md): the words, and the author if they like.</summary>
public sealed record QuoteDraft(string Text, string? Author = null);
