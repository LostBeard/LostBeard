using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ReadMeGenerator.Services;

/// <summary>
/// Keeps content/nuget-history.csv (one total per day) and draws it as a light and a dark SVG.
/// </summary>
public sealed class DownloadHistoryService
{
    private readonly ILogger<DownloadHistoryService> _logger;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private sealed record Theme(string Name, string Surface, string Line, string Ink, string Muted, string Grid);

    private static readonly Theme[] Themes =
    [
        new("light", "#ffffff", "#2a78d6", "#1f2328", "#59636e", "#e4e8ec"),
        new("dark", "#0d1117", "#3987e5", "#f0f6fc", "#9198a1", "#21262d"),
    ];

    public DownloadHistoryService(ILogger<DownloadHistoryService> logger) => _logger = logger;

    public async Task<IReadOnlyList<(DateOnly Date, long Downloads)>> UpdateAsync(
        string repoRoot, long totalToday, CancellationToken ct = default)
    {
        var path = Path.Combine(repoRoot, "content", "nuget-history.csv");
        var days = new SortedDictionary<DateOnly, long>();
        foreach (var line in (await File.ReadAllLinesAsync(path, ct)).Skip(1))
        {
            var parts = line.Split(',');
            if (parts.Length == 2)
                days[DateOnly.ParseExact(parts[0], "yyyy-MM-dd", Inv)] = long.Parse(parts[1], Inv);
        }

        // A failed NuGet query must not put a hole in the history.
        if (totalToday > 0)
            days[DateOnly.FromDateTime(DateTime.UtcNow)] = totalToday;

        var csv = new StringBuilder("date,downloads\n");
        foreach (var (date, downloads) in days)
            csv.Append(Inv, $"{date:yyyy-MM-dd},{downloads}\n");
        await File.WriteAllTextAsync(path, csv.ToString(), ct);

        var history = days.Select(d => (d.Key, d.Value)).ToList();
        foreach (var theme in Themes)
            await File.WriteAllTextAsync(
                Path.Combine(repoRoot, "assets", $"downloads-{theme.Name}.svg"), BuildSvg(history, theme), ct);
        _logger.LogInformation("Download history: {Count} days", history.Count);
        return history;
    }

    private static string BuildSvg(List<(DateOnly Date, long Downloads)> history, Theme t)
    {
        const int width = 840, height = 260, left = 56, right = 84, top = 48, bottom = 34;
        const int plotWidth = width - left - right, plotHeight = height - top - bottom;
        const string font = "-apple-system,BlinkMacSystemFont,'Segoe UI',Helvetica,Arial,sans-serif";

        var first = history[0];
        var last = history[^1];
        var totalDays = Math.Max(1, last.Date.DayNumber - first.Date.DayNumber);
        var step = TickStep(last.Downloads);
        var max = (last.Downloads / step + 1) * step;

        double X(DateOnly d) => left + (double)(d.DayNumber - first.Date.DayNumber) / totalDays * plotWidth;
        double Y(long v) => top + plotHeight - (double)v / max * plotHeight;
        string N(double v) => v.ToString("0.#", Inv);

        var svg = new StringBuilder();
        svg.Append(Inv, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {width} {height}\" role=\"img\" font-family=\"{font}\" font-size=\"13\">\n");
        svg.Append(Inv, $"<title>Total NuGet downloads: {first.Downloads:N0} on {first.Date:MMMM d, yyyy}, {last.Downloads:N0} on {last.Date:MMMM d, yyyy}</title>\n");
        svg.Append(Inv, $"<text x=\"0\" y=\"18\" font-size=\"15\" font-weight=\"600\" fill=\"{t.Ink}\">Total NuGet downloads</text>\n");

        for (long v = 0; v <= max; v += step)
        {
            svg.Append(Inv, $"<line x1=\"{left}\" x2=\"{left + plotWidth}\" y1=\"{N(Y(v))}\" y2=\"{N(Y(v))}\" stroke=\"{t.Grid}\"/>\n");
            svg.Append(Inv, $"<text x=\"{left - 10}\" y=\"{N(Y(v) + 4.5)}\" text-anchor=\"end\" fill=\"{t.Muted}\">{Short(v)}</text>\n");
        }

        // Month labels, thinned out as the history grows.
        var months = new List<DateOnly>();
        for (var m = new DateOnly(first.Date.Year, first.Date.Month, 1).AddMonths(1); m <= last.Date; m = m.AddMonths(1))
            months.Add(m);
        var every = Math.Max(1, (int)Math.Ceiling(months.Count / 9.0));
        for (var i = 0; i < months.Count; i += every)
        {
            var label = months[i].Month <= every ? months[i].ToString("MMM yyyy", Inv) : months[i].ToString("MMM", Inv);
            svg.Append(Inv, $"<text x=\"{N(X(months[i]))}\" y=\"{height - 10}\" text-anchor=\"middle\" fill=\"{t.Muted}\">{label}</text>\n");
        }

        var line = string.Join(" ", history.Select(p => $"{N(X(p.Date))},{N(Y(p.Downloads))}"));
        svg.Append(Inv, $"<polygon points=\"{left},{N(Y(0))} {line} {N(X(last.Date))},{N(Y(0))}\" fill=\"{t.Line}\" fill-opacity=\"0.12\"/>\n");
        svg.Append(Inv, $"<polyline points=\"{line}\" fill=\"none\" stroke=\"{t.Line}\" stroke-width=\"2\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>\n");
        svg.Append(Inv, $"<circle cx=\"{N(X(last.Date))}\" cy=\"{N(Y(last.Downloads))}\" r=\"5\" fill=\"{t.Line}\" stroke=\"{t.Surface}\" stroke-width=\"2\"/>\n");
        svg.Append(Inv, $"<text x=\"{N(X(last.Date) + 12)}\" y=\"{N(Y(last.Downloads) + 5)}\" font-size=\"15\" font-weight=\"600\" fill=\"{t.Ink}\">{last.Downloads:N0}</text>\n");
        return svg.Append("</svg>\n").ToString();
    }

    /// <summary>A round step that gives at most five grid lines.</summary>
    private static long TickStep(long max)
    {
        for (long power = 1; ; power *= 10)
            foreach (var m in (long[])[1, 2, 5])
                if (max / (m * power) < 5)
                    return m * power;
    }

    private static string Short(long v) => v switch
    {
        0 => "0",
        >= 1_000_000 => (v / 1_000_000.0).ToString("0.#", Inv) + "M",
        >= 1_000 => (v / 1_000.0).ToString("0.#", Inv) + "k",
        _ => v.ToString(Inv),
    };
}
