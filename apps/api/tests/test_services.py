from datetime import timedelta

import httpx

from app.config import Settings
from app.leaderboards.services import build_sources


async def test_build_sources_includes_skillssh_and_openrouterapps():
    async with httpx.AsyncClient() as http:
        by_id = {s.id: s for s in build_sources(Settings(intervals={"skillssh": timedelta(minutes=30)}), http)}
    assert by_id["skillssh"].interval == timedelta(minutes=30)
    assert by_id["openrouterapps"].interval == timedelta(hours=3)
