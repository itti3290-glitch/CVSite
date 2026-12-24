namespace CVSite.Service.Options;

/// <summary>
/// GitHub connection settings. Bound from the "GitHub" configuration section.
/// The token is never stored in code or appsettings - only in User Secrets (development)
/// or environment variables (production).
/// </summary>
public class GitHubOptions
{
    public const string SectionName = "GitHub";

    /// <summary>The GitHub user name of the portfolio owner.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Personal access token (optional, but recommended - gives private data and a higher rate limit).</summary>
    public string? Token { get; set; }
}
