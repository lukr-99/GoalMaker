using System.Globalization;
using System.Text.RegularExpressions;

namespace GoalMaker.Core.Planning;

/// <summary>
/// Quotes (docs/quotes.md), pinned by contracts/vectors/quotes.json, which the Android app and the
/// connector run too: what a form keeps of the words and the author, the order of the page, and when
/// two sets of words are the same quote.
/// </summary>
public static partial class QuoteRules
{
    /// <summary>The most characters the words keep (the Motivation widget's old limit).</summary>
    public const int MaxText = 400;

    /// <summary>The most characters the author keeps.</summary>
    public const int MaxAuthor = 200;

    /// <summary>
    /// The words and the author as they are written: both trimmed, longer ones cut to their limit, a
    /// blank author none. Null when the words are blank. Line breaks inside the words stay.
    /// </summary>
    public static QuoteDraft? Clean(string? text, string? author)
    {
        var words = Cut(text, MaxText);
        if (words.Length == 0)
        {
            return null;
        }

        var by = Cut(author, MaxAuthor);
        return new QuoteDraft(words, by.Length == 0 ? null : by);
    }

    /// <summary>By position, then when they were made, then id.</summary>
    public static IReadOnlyList<QuoteItem> Order(IEnumerable<QuoteItem> quotes) =>
        [.. quotes
            .OrderBy(quote => quote.Position)
            .ThenBy(quote => Instant(quote.CreatedAt))
            .ThenBy(quote => quote.Id, StringComparer.Ordinal)];

    /// <summary>
    /// Whether <paramref name="a"/> and <paramref name="b"/> are the same words once cleaned, letter
    /// case aside and every run of spaces and line breaks inside counted as one space.
    /// </summary>
    public static bool Same(string? a, string? b) =>
        string.Equals(Plain(a), Plain(b), StringComparison.OrdinalIgnoreCase);

    private static string Plain(string? text) => Spaces().Replace(Clean(text, null)?.Text ?? string.Empty, " ");

    // Trimmed, then cut to the limit; a cut never splits a character made of two UTF-16 halves.
    private static string Cut(string? text, int limit)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length <= limit)
        {
            return trimmed;
        }

        var end = char.IsHighSurrogate(trimmed[limit - 1]) ? limit - 1 : limit;
        return trimmed[..end];
    }

    private static DateTimeOffset Instant(string? text) => string.IsNullOrEmpty(text)
        ? DateTimeOffset.UnixEpoch
        : DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
