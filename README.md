# CV Site – GitHub Portfolio API

A .NET Core Web API server that pulls a developer's portfolio from GitHub (through the **Octokit** package), and can search all public GitHub repositories.

## Code structure

| Project | Type | What it does |
|---|---|---|
| `CVSite.Service` | Class Library | Connects to GitHub with Octokit (`GitHubService`), the settings class (`GitHubOptions`) and the models |
| `CVSite.Api` | Web API | The controller (`GitHubController`) and the caching decorator (`CachedGitHubService`) |

## API

| Method | URL | Description |
|---|---|---|
| GET | `/api/github/portfolio` | My repositories, each with: languages, last commit (date and message), stars, forks, number of pull requests, site link (Homepage), GitHub link |
| GET | `/api/github/search?name=&language=&userName=` | Search all public repositories. All parameters are optional (at least one is needed). Example: `?name=todo&language=C%23` |

Ready-made requests are in [`CVSite.Api/CVSite.Api.http`](CVSite.Api/CVSite.Api.http).

## Setup – user name and token (User Secrets)

The token is **never** written in the code or in `appsettings.json`. In development it is kept in `secrets.json` (User Secrets), outside the project folder:

```bash
cd CVSite.Api
dotnet user-secrets set "GitHub:UserName" "<your GitHub user name>"
dotnet user-secrets set "GitHub:Token" "<your personal access token>"
```

In production use environment variables instead: `GitHub__UserName`, `GitHub__Token`.

The values reach `GitHubService` through the **Options pattern** (`IOptions<GitHubOptions>`, from the `GitHub` section).

## Running

```bash
dotnet run --project CVSite.Api
```

Then open `http://localhost:5069/api/github/portfolio`.

## Caching

`GetPortfolio` changes rarely, so its result is cached in memory (`IMemoryCache`) with a **decorator** registered through **Scrutor**:

```csharp
builder.Services.AddScoped<IGitHubService, GitHubService>();
builder.Services.Decorate<IGitHubService, CachedGitHubService>();
```

* **Challenge – freshness check:** on every call the decorator gets the owner's latest GitHub activity (`Activity.Events.GetAllUserPerformed`). If there was activity after the data was fetched, the cache is cleared and the data is fetched again. Otherwise the cached copy is returned.
* **Safety net:** the entry also expires every few minutes (`Cache:PortfolioMinutes`, 10 by default).
* Search results are cached for 2 minutes per set of search criteria (`Cache:SearchMinutes`).
