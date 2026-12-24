using CVSite.Service.Models;
using CVSite.Service.Options;
using Microsoft.Extensions.Options;
using Octokit;

namespace CVSite.Service.Services;

/// <summary>Talks to GitHub through Octokit.</summary>
public class GitHubService : IGitHubService
{
    private readonly GitHubClient _client;
    private readonly GitHubOptions _options;

    public GitHubService(IOptions<GitHubOptions> options)
    {
        _options = options.Value;
        _client = new GitHubClient(new ProductHeaderValue("CVSite"));

        if (!string.IsNullOrWhiteSpace(_options.Token))
        {
            _client.Credentials = new Credentials(_options.Token);
        }
    }

    private bool HasToken => !string.IsNullOrWhiteSpace(_options.Token);

    public async Task<IReadOnlyList<PortfolioRepository>> GetPortfolioAsync()
    {
        IReadOnlyList<Repository> repositories;

        if (HasToken)
        {
            // With a token we can also see the owner's private repositories.
            repositories = await _client.Repository.GetAllForCurrent(new RepositoryRequest
            {
                Affiliation = RepositoryAffiliation.Owner,
                Sort = RepositorySort.Updated,
                Direction = SortDirection.Descending
            });
        }
        else
        {
            EnsureUserName();
            repositories = await _client.Repository.GetAllForUser(_options.UserName);
        }

        // Each detail comes from a different Octokit call, so run them for all repositories in parallel.
        var tasks = repositories.Select(BuildPortfolioRepositoryAsync);
        var result = await Task.WhenAll(tasks);

        return result.OrderByDescending(r => r.LastCommitDate ?? r.UpdatedAt).ToList();
    }

    private async Task<PortfolioRepository> BuildPortfolioRepositoryAsync(Repository repo)
    {
        var owner = repo.Owner.Login;
        var name = repo.Name;

        var languagesTask = _client.Repository.GetAllLanguages(owner, name);
        var lastCommitTask = GetLastCommitAsync(owner, name);
        var pullRequestsTask = _client.PullRequest.GetAllForRepository(owner, name,
            new PullRequestRequest { State = ItemStateFilter.All });

        await Task.WhenAll(languagesTask, lastCommitTask, pullRequestsTask);

        var lastCommit = lastCommitTask.Result;

        return new PortfolioRepository
        {
            Name = name,
            Description = repo.Description,
            IsPrivate = repo.Private,
            HtmlUrl = repo.HtmlUrl,
            Homepage = string.IsNullOrWhiteSpace(repo.Homepage) ? null : repo.Homepage,
            Languages = languagesTask.Result.ToDictionary(l => l.Name, l => l.NumberOfBytes),
            LastCommitDate = lastCommit?.Commit.Committer?.Date ?? lastCommit?.Commit.Author?.Date,
            LastCommitMessage = lastCommit?.Commit.Message,
            Stars = repo.StargazersCount,
            Forks = repo.ForksCount,
            PullRequestsCount = pullRequestsTask.Result.Count,
            CreatedAt = repo.CreatedAt,
            UpdatedAt = repo.UpdatedAt
        };
    }

    private async Task<GitHubCommit?> GetLastCommitAsync(string owner, string name)
    {
        try
        {
            var commits = await _client.Repository.Commit.GetAll(owner, name,
                new ApiOptions { PageSize = 1, PageCount = 1, StartPage = 1 });
            return commits.FirstOrDefault();
        }
        catch (ApiException e) when (e.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            // 409 = the repository is empty (no commits yet).
            return null;
        }
    }

    public async Task<IReadOnlyList<RepositorySearchResult>> SearchRepositoriesAsync(
        string? name, string? language, string? userName)
    {
        // Build the GitHub search query: "<name> in:name language:<lang> user:<user>"
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(name))
            parts.Add($"{name.Trim()} in:name");
        if (!string.IsNullOrWhiteSpace(language))
            parts.Add($"language:{NormalizeLanguage(language)}");
        if (!string.IsNullOrWhiteSpace(userName))
            parts.Add($"user:{userName.Trim()}");

        if (parts.Count == 0)
            throw new ArgumentException("Give at least one search criterion: name, language or userName.");

        var request = new SearchRepositoriesRequest(string.Join(" ", parts))
        {
            SortField = RepoSearchSort.Stars,
            Order = SortDirection.Descending,
            PerPage = 50
        };

        var result = await _client.Search.SearchRepo(request);

        return result.Items.Select(r => new RepositorySearchResult
        {
            Name = r.Name,
            FullName = r.FullName,
            Owner = r.Owner.Login,
            Description = r.Description,
            Language = r.Language,
            HtmlUrl = r.HtmlUrl,
            Homepage = string.IsNullOrWhiteSpace(r.Homepage) ? null : r.Homepage,
            Stars = r.StargazersCount,
            Forks = r.ForksCount,
            UpdatedAt = r.UpdatedAt
        }).ToList();
    }

    public async Task<DateTimeOffset?> GetLastUserActivityAsync()
    {
        EnsureUserName();

        var events = await _client.Activity.Events.GetAllUserPerformed(_options.UserName,
            new ApiOptions { PageSize = 1, PageCount = 1, StartPage = 1 });

        return events.FirstOrDefault()?.CreatedAt;
    }

    /// <summary>
    /// '#' and '+' break the query string, so use GitHub's language aliases:
    /// "C#" -> "csharp", "C++" -> "cpp", "F#" -> "fsharp", "Objective-C" -> "objective-c".
    /// </summary>
    private static string NormalizeLanguage(string language) =>
        language.Trim().ToLowerInvariant()
            .Replace("#", "sharp")
            .Replace("++", "pp")
            .Replace(' ', '-');

    private void EnsureUserName()
    {
        if (string.IsNullOrWhiteSpace(_options.UserName))
            throw new InvalidOperationException(
                "GitHub:UserName is not configured. Set it with: dotnet user-secrets set \"GitHub:UserName\" \"<your user>\"");
    }
}
