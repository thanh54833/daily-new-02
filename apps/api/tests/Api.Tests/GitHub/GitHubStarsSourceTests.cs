using System.Net;
using Api.Features.GitHub;
using Api.Features.Leaderboards;
using Api.Tests.Arena;

namespace Api.Tests.GitHub;

public class GitHubStarsSourceTests
{
    private static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
    private static readonly string[] Repos = ["ollama/ollama", "ggml-org/llama.cpp", "vllm-project/vllm"];

    private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(body) };

    [Fact]
    public void Parse_ranks_repos_by_stars_descending()
    {
        var entries = GitHubStarsSource.Parse([Fx("github_vllm-project_vllm.json"), Fx("github_ollama_ollama.json"), Fx("github_ggml-org_llama.cpp.json")]);

        Assert.Equal([1, 2, 3], entries.Select(e => e.Rank));
        Assert.Equal(entries.Select(e => e.Value).OrderDescending(), entries.Select(e => e.Value));
        Assert.Equal("stars", entries[0].Unit);
        Assert.Contains("/", entries[0].Name, StringComparison.Ordinal);
        Assert.True(entries[0].Extra.ContainsKey("url"));
    }

    [Fact]
    public void Parse_throws_when_stargazers_count_missing() =>
        Assert.Throws<SourceParseException>(() => GitHubStarsSource.Parse(["""{"full_name":"a/b"}"""]));

    [Fact]
    public async Task FetchAsync_calls_each_repo_with_headers_and_optional_token()
    {
        var handler = new FuncHandler(req => Json(Fx("github_" + req.RequestUri!.AbsolutePath.Replace("/repos/", "", StringComparison.Ordinal).Replace('/', '_') + ".json")));
        using var http = new HttpClient(handler);

        var boards = await new GitHubStarsSource(http, Repos, token: "t0ken").FetchAsync(TestContext.Current.CancellationToken);

        var board = Assert.Single(boards);
        Assert.Equal("github/stars", board.BoardKey);
        Assert.Equal(3, board.Entries.Count);
        Assert.Equal(Repos.Select(r => $"/repos/{r}"), handler.Requests.Select(u => u.AbsolutePath));
    }

    [Fact]
    public async Task FetchAsync_sends_bearer_token_only_when_configured()
    {
        string? auth = "unset";
        var handler = new FuncHandler(req =>
        {
            auth = req.Headers.Authorization?.ToString();
            return Json(Fx("github_ollama_ollama.json"));
        });
        using var http = new HttpClient(handler);
        await new GitHubStarsSource(http, ["ollama/ollama"], token: null).FetchAsync(TestContext.Current.CancellationToken);
        Assert.Null(auth);
        await new GitHubStarsSource(http, ["ollama/ollama"], token: "abc").FetchAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Bearer abc", auth);
    }

    [Fact]
    public async Task FetchAsync_names_the_missing_repo_on_404()
    {
        using var http = new HttpClient(new FuncHandler(_ => Json("""{"message":"Not Found"}""", HttpStatusCode.NotFound)));
        var ex = await Assert.ThrowsAsync<SourceParseException>(() => new GitHubStarsSource(http, ["no/such"], null).FetchAsync(TestContext.Current.CancellationToken));
        Assert.Contains("no/such", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FetchAsync_explains_rate_limit_and_suggests_token()
    {
        using var http = new HttpClient(new FuncHandler(_ => Json("""{"message":"API rate limit exceeded"}""", HttpStatusCode.Forbidden)));
        var ex = await Assert.ThrowsAsync<SourceParseException>(() => new GitHubStarsSource(http, ["a/b"], null).FetchAsync(TestContext.Current.CancellationToken));
        Assert.Contains("token", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
