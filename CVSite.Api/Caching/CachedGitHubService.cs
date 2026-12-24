using CVSite.Service.Models;
using CVSite.Service.Services;
using Microsoft.Extensions.Caching.Memory;

namespace CVSite.Api.Caching;

/// <summary>
/// Decorator (registered with Scrutor) that adds in-memory caching to <see cref="IGitHubService"/>.
///
/// GetPortfolio:
///   * The result is kept in the cache, together with the time it was fetched.
///   * Challenge: on every call we ask GitHub for the owner's latest activity. If there was
///     activity after the data was fetched, the cache is cleared and the data is fetched again.
///     Otherwise the cached copy is returned.
///   * As a safety net the entry also expires on its own every few minutes (absolute expiration).
/// SearchRepositories: cached for a short time per search criteria.
/// </summary>
public class CachedGitHubService : IGitHubService
{
    private const string PortfolioCacheKey = "portfolio";

    private readonly IGitHubService _inner;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedGitHubService> _logger;
    private readonly TimeSpan _portfolioExpiration;
    private readonly TimeSpan _searchExpiration;

    public CachedGitHubService(IGitHubService inner, IMemoryCache cache,
        IConfiguration configuration, ILogger<CachedGitHubService> logger)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
        _portfolioExpiration = TimeSpan.FromMinutes(configuration.GetValue("Cache:PortfolioMinutes", 10));
        _searchExpiration = TimeSpan.FromMinutes(configuration.GetValue("Cache:SearchMinutes", 2));
    }

    private record CachedPortfolio(IReadOnlyList<PortfolioRepository> Data, DateTimeOffset FetchedAt);

    public async Task<IReadOnlyList<PortfolioRepository>> GetPortfolioAsync()
    {
        if (_cache.TryGetValue(PortfolioCacheKey, out CachedPortfolio? cached) && cached is not null)
        {
            if (!await HasActivitySinceAsync(cached.FetchedAt))
            {
                _logger.LogInformation("Portfolio returned from cache (fetched at {FetchedAt})", cached.FetchedAt);
                return cached.Data;
            }

            _logger.LogInformation("New GitHub activity since {FetchedAt} - clearing the portfolio cache", cached.FetchedAt);
            _cache.Remove(PortfolioCacheKey);
        }

        var fetchedAt = DateTimeOffset.UtcNow;
        var data = await _inner.GetPortfolioAsync();

        _cache.Set(PortfolioCacheKey, new CachedPortfolio(data, fetchedAt), _portfolioExpiration);
        _logger.LogInformation("Portfolio fetched from GitHub and cached");

        return data;
    }

    private async Task<bool> HasActivitySinceAsync(DateTimeOffset fetchedAt)
    {
        try
        {
            var lastActivity = await _inner.GetLastUserActivityAsync();
            return lastActivity.HasValue && lastActivity.Value > fetchedAt;
        }
        catch (Exception e)
        {
            // If the check itself fails (e.g. rate limit), keep serving the cached data.
            _logger.LogWarning(e, "Could not check GitHub activity - using the cached portfolio");
            return false;
        }
    }

    public Task<IReadOnlyList<RepositorySearchResult>> SearchRepositoriesAsync(
        string? name, string? language, string? userName)
    {
        var key = $"search:{name?.Trim().ToLowerInvariant()}|{language?.Trim().ToLowerInvariant()}|{userName?.Trim().ToLowerInvariant()}";

        return _cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _searchExpiration;
            return _inner.SearchRepositoriesAsync(name, language, userName);
        })!;
    }

    // Always live - this is what decides whether the cache is still fresh.
    public Task<DateTimeOffset?> GetLastUserActivityAsync() => _inner.GetLastUserActivityAsync();
}
