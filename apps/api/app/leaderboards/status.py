from __future__ import annotations

from datetime import datetime, timedelta

from .models import BoardState, StoredSnapshot


def compute_state(
    last_ok: StoredSnapshot | None, last_error: StoredSnapshot | None, interval: timedelta, now: datetime
) -> BoardState:
    if last_ok is None and last_error is None:
        return BoardState.EMPTY
    if last_error is not None and (last_ok is None or last_error.fetched_at > last_ok.fetched_at):
        return BoardState.ERROR
    assert last_ok is not None
    return BoardState.STALE if now - last_ok.fetched_at > 2 * interval else BoardState.OK
