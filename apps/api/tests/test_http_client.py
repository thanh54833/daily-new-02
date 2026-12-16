import pytest

from app.http_client import FetchHttpClient, HttpStatusError


def make_client(status: int = 200, body: str = "hello"):
    calls = []

    async def fake_fetch(url, headers, timeout_s):
        calls.append((url, headers, timeout_s))
        return status, body

    return FetchHttpClient(fake_fetch, timeout=12.0), calls


async def test_get_returns_status_text_and_is_success():
    client, _ = make_client(200, "hello")
    res = await client.get("https://x.test/a")
    assert (res.status_code, res.text, res.is_success) == (200, "hello", True)


async def test_get_sends_default_user_agent_merged_with_headers_and_timeout():
    client, calls = make_client()
    await client.get("https://x.test/a", headers={"Authorization": "Bearer t"})
    url, headers, timeout = calls[0]
    assert url == "https://x.test/a"
    assert headers["Authorization"] == "Bearer t"
    assert headers["User-Agent"] == "daily-new-leaderboard/1.0"
    assert timeout == 12.0


async def test_caller_user_agent_wins_over_default():
    client, calls = make_client()
    await client.get("https://x.test/a", headers={"User-Agent": "custom"})
    assert calls[0][1]["User-Agent"] == "custom"


@pytest.mark.parametrize("status", [404, 429, 500, 503])
async def test_raise_for_status_raises_for_error_statuses(status):
    client, _ = make_client(status)
    res = await client.get("https://x.test/a")
    assert res.is_success is False
    with pytest.raises(HttpStatusError, match=f"HTTP {status}"):
        res.raise_for_status()


async def test_raise_for_status_is_silent_for_2xx():
    client, _ = make_client(204)
    (await client.get("https://x.test/a")).raise_for_status()
