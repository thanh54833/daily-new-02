from __future__ import annotations

import hmac
import math

from fastapi import APIRouter, Request

from app.problem import ProblemError

from .models import BoardInfo, BoardState, LeaderboardSource, SnapshotStatus
from .schemas import BoardCard, EntryDto, RefreshResponse
from .services import Leaderboards
from .status import compute_state

CARD_ENTRY_LIMIT = 10
router = APIRouter(prefix="/leaderboards")


def _svc(request: Request) -> Leaderboards:
    return request.app.state.leaderboards


async def _build_card(svc: Leaderboards, source: LeaderboardSource, board: BoardInfo, limit: int | None) -> BoardCard:
    ok = await svc.store.latest(board.key, SnapshotStatus.OK, entry_limit=limit)
    err = await svc.store.latest(board.key, SnapshotStatus.ERROR)
    state = compute_state(ok, err, source.interval, svc.clock())
    entries = (ok.entries if ok else [])[:limit]
    return BoardCard(
        key=board.key,
        sourceId=source.id,
        sourceName=source.display_name,
        title=board.title,
        state=state.value,
        fetchedAt=ok.fetched_at if ok else None,
        error=err.error if state is BoardState.ERROR and err else None,
        entries=[EntryDto(rank=e.rank, name=e.name, value=e.value, unit=e.unit, extra=e.extra) for e in entries],
    )


def _bearer_ok(request: Request) -> bool:
    """True chỉ khi đã cấu hình secret và header `Authorization: Bearer <secret>` khớp (so sánh hằng thời gian)."""
    secret = request.app.state.refresh_token
    scheme, _, credential = request.headers.get("authorization", "").partition(" ")
    if not secret or scheme.lower() != "bearer" or not credential:
        return False
    return hmac.compare_digest(credential.encode(), secret.encode())


@router.get("", name="ListLeaderboards")
async def list_leaderboards(request: Request) -> list[BoardCard]:
    svc = _svc(request)
    return [await _build_card(svc, s, b, CARD_ENTRY_LIMIT) for s in svc.sources for b in s.boards]


@router.get("/{source_id}/{board_id}", name="GetLeaderboard")
async def get_leaderboard(source_id: str, board_id: str, request: Request) -> BoardCard:
    svc = _svc(request)
    key = f"{source_id}/{board_id}"
    source = next((s for s in svc.sources if s.id == source_id), None)
    board = next((b for b in source.boards if b.key == key), None) if source else None
    if source is None or board is None:
        raise ProblemError(404, "Không có bảng xếp hạng này", key)
    return await _build_card(svc, source, board, None)


@router.post("/{source_id}/refresh", name="RefreshLeaderboardSource")
async def refresh_source(source_id: str, request: Request) -> RefreshResponse:
    svc = _svc(request)
    if not _bearer_ok(request):
        raise ProblemError(403, "Cần Authorization: Bearer <token> hợp lệ")
    source = next((s for s in svc.sources if s.id == source_id), None)
    if source is None:
        raise ProblemError(404, "Không có nguồn này", source_id)
    retry_after = await svc.cooldown.try_acquire(source_id)
    if retry_after is not None:
        raise ProblemError(
            429, "Refresh quá dày, thử lại sau", headers={"Retry-After": str(math.ceil(retry_after.total_seconds()))}
        )
    await svc.runner.run(source)
    return RefreshResponse(boards=[await _build_card(svc, source, b, CARD_ENTRY_LIMIT) for b in source.boards])
