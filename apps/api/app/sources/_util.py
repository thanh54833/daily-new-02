from __future__ import annotations

import json
from typing import Any

from app.leaderboards.models import SourceParseError


def load_json(text: str, error: str) -> Any:
    try:
        return json.loads(text)
    except json.JSONDecodeError as ex:
        raise SourceParseError(error) from ex


def is_number(v: Any) -> bool:
    return isinstance(v, int | float) and not isinstance(v, bool)


def is_str(v: Any) -> bool:
    return isinstance(v, str)


def fmt_number(v: float) -> str:
    """Như double.ToString(InvariantCulture) của .NET: 3.0 -> "3"."""
    return str(int(v)) if float(v).is_integer() else repr(float(v))
