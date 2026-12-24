namespace CVSite.Service.Models;

/// <summary>A repository of the portfolio owner, with the details shown in the portfolio.</summary>
public class PortfolioRepository
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPrivate { get; set; }

    /// <summary>Link to the repository page on GitHub.</summary>
    public string HtmlUrl { get; set; } = string.Empty;

    /// <summary>Link to the project's site (the "Website" field of the repo), if there is one.</summary>
    public string? Homepage { get; set; }

    /// <summary>Languages the code is written in, with the number of bytes of each.</summary>
    public Dictionary<string, long> Languages { get; set; } = new();

    public DateTimeOffset? LastCommitDate { get; set; }
    public string? LastCommitMessage { get; set; }

    public int Stars { get; set; }
    public int Forks { get; set; }
    public int PullRequestsCount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
