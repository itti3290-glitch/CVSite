using CVSite.Service.Models;
using CVSite.Service.Services;
using Microsoft.AspNetCore.Mvc;
using Octokit;

namespace CVSite.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GitHubController : ControllerBase
{
    private readonly IGitHubService _gitHubService;

    public GitHubController(IGitHubService gitHubService)
    {
        _gitHubService = gitHubService;
    }

    /// <summary>My repositories: languages, last commit, stars, pull requests and site link.</summary>
    // GET api/github/portfolio
    [HttpGet("portfolio")]
    public async Task<ActionResult<IReadOnlyList<PortfolioRepository>>> GetPortfolio()
    {
        try
        {
            return Ok(await _gitHubService.GetPortfolioAsync());
        }
        catch (InvalidOperationException e)
        {
            return Problem(e.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (ApiException e)
        {
            return Problem(e.Message, statusCode: (int)e.StatusCode);
        }
    }

    /// <summary>Search all public repositories on GitHub. All parameters are optional, at least one is needed.</summary>
    // GET api/github/search?name=todo&language=C%23&userName=octocat
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<RepositorySearchResult>>> SearchRepositories(
        [FromQuery] string? name, [FromQuery] string? language, [FromQuery] string? userName)
    {
        try
        {
            return Ok(await _gitHubService.SearchRepositoriesAsync(name, language, userName));
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
        catch (ApiException e)
        {
            return Problem(e.Message, statusCode: (int)e.StatusCode);
        }
    }
}
