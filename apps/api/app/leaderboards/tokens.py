from __future__ import annotations

import math
import re

_NUMBER = re.compile(r"^[+-]?(\d+(\.\d*)?|\.\d+)([eE][+-]?\d+)?$")
_MULTIPLIERS = {"K": 1e3, "M": 1e6, "B": 1e9, "T": 1e12}


def parse_token_count(text: str | None) -> float | None:
    """Đọc "84.6T tokens", "933B", "3.8K", "1,234" thành số; None nếu không đọc được."""
    if text is None or not text.strip():
        return None
    s = text.strip()
    if s.lower().endswith("tokens"):
        s = s[: -len("tokens")].strip()
    s = s.replace(",", "")
    multiplier = 1.0
    if s and s[-1].upper() in _MULTIPLIERS:
        multiplier = _MULTIPLIERS[s[-1].upper()]
        s = s[:-1]
    if not _NUMBER.match(s):
        return None
    result = float(s) * multiplier
    return result if math.isfinite(result) else None
