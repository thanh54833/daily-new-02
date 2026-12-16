import json

import httpx
import pytest

from app.leaderboards.models import SourceParseError
from app.sources.artificial_analysis import ArtificialAnalysisSource, parse

from .conftest import client_for

P1 = [("Model A", 59), ("Model B", 61.5), ("Model C", None), ("Model D", 40)]
P2 = [("Model E", 55), ("Model F", 30), ("Model G", 52.25)]


def page(n: int, has_more: bool, models) -> str:
    data = [
        {
            "id": f"id-{n}-{i}",
            "name": name,
            "model_creator": {"id": "c1", "name": f"Creator {i % 2}"},
            "evaluations": {"artificial_analysis_intelligence_index": idx},
        }
        for i, (name, idx) in enumerate(models)
    ]
    return json.dumps({"tier": "free", "pagination": {"page": n, "has_more": has_more}, "data": data})


def test_parse_sorts_by_index_descending_and_skips_null_index():
    entries = parse([page(1, True, P1), page(2, False, P2)])
    assert [e.name for e in entries] == ["Model B", "Model A", "Model E", "Model G", "Model D", "Model F"]
    assert [e.rank for e in entries] == [1, 2, 3, 4, 5, 6]
    assert entries[0].unit == "score"
    assert entries[0].value == 61.5
    assert entries[0].extra["creator"] == "Creator 1"


def test_parse_throws_when_data_missing():
    with pytest.raises(SourceParseError):
        parse(['{"tier":"free"}'])


def test_parse_throws_when_fewer_than_5_models_have_an_index():
    with pytest.raises(SourceParseError):
        parse([page(1, False, [("A", 1), ("B", None)])])


async def test_fetch_follows_pagination_and_sends_api_key():
    reqs = []

    def handler(req):
        reqs.append(req)
        assert req.headers["x-api-key"] == "secret"
        return httpx.Response(200, text=page(2, False, P2) if "page=2" in str(req.url) else page(1, True, P1))

    (board,) = await ArtificialAnalysisSource(client_for(handler), "secret").fetch()
    assert len(reqs) == 2
    assert all(r.url.path == "/api/v2/language/models/free" for r in reqs)
    assert board.board_key == "artificialanalysis/intelligence"
    assert len(board.entries) == 6


async def test_fetch_stops_after_max_pages():
    count = 0

    def handler(_):
        nonlocal count
        count += 1
        return httpx.Response(200, text=page(1, True, P1))

    await ArtificialAnalysisSource(client_for(handler), "k").fetch()
    assert count == 10


@pytest.mark.parametrize(("code", "word"), [(401, "key"), (429, "quota")])
async def test_fetch_explains_auth_and_rate_limit_errors(code, word):
    with pytest.raises(SourceParseError, match=f"(?i){word}"):
        await ArtificialAnalysisSource(client_for(lambda _: httpx.Response(code)), "k").fetch()
