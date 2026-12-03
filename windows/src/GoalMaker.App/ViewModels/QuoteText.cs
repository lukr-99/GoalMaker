namespace GoalMaker.App.ViewModels;

/// <summary>
/// A quote's words on one short line, for the places that name a quote rather than show it: a card's
/// menu, its undo message and the Activity page. The words themselves are never changed.
/// </summary>
public static class QuoteText
{
    /// <summary>How many characters the line keeps before it ends in an ellipsis.</summary>
    public const int ShortLength = 60;

    /// <summary>Every run of spaces and line breaks as one space, cut at a word near <see cref="ShortLength"/>.</summary>
    public static string Short(string? words)
    {
        var line = string.Join(' ', (words ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= ShortLength)
        {
            return line;
        }

        var cut = line.LastIndexOf(' ', ShortLength);
        var end = cut > ShortLength / 2 ? cut : ShortLength;
        if (char.IsHighSurrogate(line[end - 1]))
        {
            end--;
        }

        return line[..end].TrimEnd() + "…";
    }
}
