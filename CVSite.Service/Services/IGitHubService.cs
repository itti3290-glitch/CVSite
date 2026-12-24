using CVSite.Service.Models;

namespace CVSite.Service.Services;

public interface IGitHubService
{
    /// <summary>Returns the owner's repositories with languages, last commit, stars, pull requests and site link.</summary>
    Task<IReadOnlyList<PortfolioRepository>> GetPortfolioAsync();

    /// <summary>Searches all public repositories on GitHub. Every parameter is optional.</summary>
    Task<IReadOnlyList<RepositorySearchResult>> SearchRepositoriesAsync(string? name, string? language, string? userName);

    /// <summary>Time of the owner's latest activity on GitHub (push, new repo, PR...), or null if none was found.</summary>
    Task<DateTimeOffset?> GetLastUserActivityAsync();
}
