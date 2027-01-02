using System.Text.Json;
using Microsoft.Extensions.Logging;
using ReadMeGenerator.Models;

namespace ReadMeGenerator.Services;

/// <summary>Loads the projects listed in content/projects.json and adds their stars and downloads.</summary>
public sealed class GitHubRepoService
{
    private readonly GitHubApiClient _api;
    private readonly ILogger<GitHubRepoService> _logger;
    private const string Username = "LostBeard";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public GitHubRepoService(GitHubApiClient api, ILogger<GitHubRepoService> logger)
    {
        _api = api;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RepoPin>> GetProjectsAsync(
        string repoRoot, NuGetProfileStats nuget, CancellationToken ct = default)
    {
        var path = Path.Combine(repoRoot, "content", "projects.json");
        var entries = JsonSerializer.Deserialize<List<ProjectEntry>>(await File.ReadAllTextAsync(path, ct), JsonOptions) ?? [];
        var pins = new List<RepoPin>();
        foreach (var entry in entries)
        {
            var json = await _api.TryGetStringAsync($"repos/{Username}/{entry.Repo}", ct);
            if (json is null)
            {
                _logger.LogWarning("{Repo} in projects.json was not found on GitHub; left out", entry.Repo);
                continue;
            }
            using var doc = JsonDocument.Parse(json);
            long downloads = 0;
            if (entry.Package is { } package && !nuget.DownloadsByPackage.TryGetValue(package, out downloads))
                _logger.LogWarning("{Package} in projects.json was not found on NuGet", package);
            pins.Add(new RepoPin
            {
                Name = entry.Repo,
                Url = doc.RootElement.GetProperty("html_url").GetString()!,
                Description = entry.Text,
                TryUrl = entry.TryUrl,
                Package = entry.Package,
                Stars = doc.RootElement.GetProperty("stargazers_count").GetInt32(),
                Downloads = downloads,
            });
        }
        return pins;
    }
}
