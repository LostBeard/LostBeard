namespace ReadMeGenerator.Models;

/// <summary>One entry of content/projects.json.</summary>
public sealed class ProjectEntry
{
    public string Repo { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>Live demo or site. Optional.</summary>
    public string? TryUrl { get; set; }
    /// <summary>NuGet package whose downloads are shown. Optional.</summary>
    public string? Package { get; set; }
}

public sealed class RepoPin
{
    public required string Name { get; init; }
    public required string Url { get; init; }
    public required string Description { get; init; }
    public string? TryUrl { get; init; }
    public string? Package { get; init; }
    public int Stars { get; init; }
    public long Downloads { get; init; }
}
