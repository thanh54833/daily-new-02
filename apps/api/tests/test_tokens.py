import pytest

from app.leaderboards.tokens import parse_token_count


@pytest.mark.parametrize(
    ("text", "expected"),
    [("84.6T tokens", 84.6e12), ("11T", 11e12), ("933B", 933e9), ("1.5M", 1.5e6), ("3.8K", 3800), ("1,234", 1234), ("0", 0)],
)
def test_reads_suffixes(text, expected):
    assert parse_token_count(text) == pytest.approx(expected)


@pytest.mark.parametrize("text", ["", "n/a", "T", "Infinity", "NaN", "9e305T", "1e400", "1_0", None])
def test_rejects_garbage(text):
    assert parse_token_count(text) is None
