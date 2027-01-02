using ReadMeGenerator.Models;

namespace ReadMeGenerator.Services;

/// <summary>Reads content/quotes.txt: one "quote | author" per line, # for comments.</summary>
public static class QuoteService
{
    public static async Task<IReadOnlyList<Quote>> LoadAsync(string repoRoot, CancellationToken ct = default)
    {
        var lines = await File.ReadAllLinesAsync(Path.Combine(repoRoot, "content", "quotes.txt"), ct);
        return lines.Select(Parse).OfType<Quote>().ToList();
    }

    /// <summary>Moves one line down the list each day.</summary>
    public static Quote? ForDay(IReadOnlyList<Quote> quotes, DateOnly day) =>
        quotes.Count == 0 ? null : quotes[day.DayNumber % quotes.Count];

    private static Quote? Parse(string line)
    {
        line = line.Trim();
        if (line.Length == 0 || line.StartsWith('#'))
            return null;
        // The last bar separates the author, so a quote may contain one. Quotation marks are optional.
        var bar = line.LastIndexOf('|');
        var text = (bar < 0 ? line : line[..bar]).Trim();
        if (text.Length > 1 && text[0] == '"' && text[^1] == '"')
            text = text[1..^1];
        return text.Length == 0 ? null : new Quote(text, bar < 0 ? "" : line[(bar + 1)..].Trim());
    }
}
