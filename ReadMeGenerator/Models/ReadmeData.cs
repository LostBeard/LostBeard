namespace ReadMeGenerator.Models;

/// <summary>
/// Shared state populated before HtmlRenderer runs README.razor.
/// </summary>
public sealed class ReadmeData
{
    public NuGetProfileStats NuGet { get; set; } = new();
    public IReadOnlyList<RepoPin> Projects { get; set; } = [];
    public IReadOnlyList<Quote> Quotes { get; set; } = [];
    public Quote? QuoteOfTheDay { get; set; }
    public (DateOnly Date, long Downloads) FirstRecord { get; set; }
    public FundingStats Monthly { get; set; } = new();
    public FundingStats Hardware { get; set; } = new();
}
