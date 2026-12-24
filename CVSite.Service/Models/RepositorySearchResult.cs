namespace CVSite.Service.Models;

/// <summary>A public repository returned by the general GitHub search.</summary>
public class RepositorySearchResult
{
    public string Name { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Language { get; set; }
    public string HtmlUrl { get; set; } = string.Empty;
    public string? Homepage { get; set; }
    public int Stars { get; set; }
    public int Forks { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
