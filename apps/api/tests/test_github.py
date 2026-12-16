import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.github import GitHubStarsSource, parse

from .conftest import client_for, fx

REPOS = ["ollama/ollama", "ggml-org/llama.cpp", "vllm-project/vllm"]


def test_parse_ranks_repos_by_stars_descending():
    entries = parse([fx("github_vllm-project_vllm.json"), fx("github_ollama_ollama.json"), fx("github_ggml-org_llama.cpp.json")])
    assert [e.rank for e in entries] == [1, 2, 3]
    values = [e.value for e in entries]
    assert values == sorted(values, reverse=True)
    assert entries[0].unit == "stars"
    assert "/" in entries[0].name
    assert "url" in entries[0].extra


def test_parse_throws_when_stargazers_count_missing():
    with pytest.raises(SourceParseError):
        parse(['{"full_name":"a/b"}'])


async def test_fetch_calls_each_repo():
    paths = []

    def handler(req):
        paths.append(req.url.path)
        return httpx.Response(200, text=fx("github_" + req.url.path.replace("/repos/", "").replace("/", "_") + ".json"))

    (board,) = await GitHubStarsSource(client_for(handler), REPOS, "t0ken").fetch()
    assert board.board_key == "github/stars"
    assert len(board.entries) == 3
    assert paths == [f"/repos/{r}" for r in REPOS]


async def test_fetch_sends_bearer_token_only_when_configured():
    auth = []

    def handler(req):
        auth.append(req.headers.get("authorization"))
        return httpx.Response(200, text=fx("github_ollama_ollama.json"))

    http = client_for(handler)
    await GitHubStarsSource(http, ["ollama/ollama"], None).fetch()
    await GitHubStarsSource(http, ["ollama/ollama"], "abc").fetch()
    assert auth == [None, "Bearer abc"]


async def test_fetch_names_the_missing_repo_on_404():
    http = client_for(lambda _: httpx.Response(404, json={"message": "Not Found"}))
    with pytest.raises(SourceParseError, match="no/such"):
        await GitHubStarsSource(http, ["no/such"], None).fetch()


async def test_fetch_explains_rate_limit_and_suggests_token():
    http = client_for(lambda _: httpx.Response(403, json={"message": "API rate limit exceeded"}))
    with pytest.raises(SourceParseError, match=r"(?i)token"):
        await GitHubStarsSource(http, ["a/b"], None).fetch()
