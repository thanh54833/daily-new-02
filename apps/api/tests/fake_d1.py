"""D1 giả bằng sqlite3, cùng bề mặt binding D1 trong Python Workers: prepare().bind().run()/first()/all(), batch().

Giữ các giới hạn của D1 để test bắt được lỗi vượt giới hạn: tối đa 100 tham số bind mỗi câu lệnh.
"""

from __future__ import annotations

import sqlite3
from types import SimpleNamespace

from app.leaderboards.store import MIGRATION

MAX_BOUND_PARAMS = 100


class FakeStatement:
    def __init__(self, db: FakeD1, sql: str, args: tuple = ()) -> None:
        self._d1 = db
        self.sql = sql
        self.args = args

    def bind(self, *args) -> FakeStatement:
        if len(args) > MAX_BOUND_PARAMS:
            raise ValueError(f"D1_ERROR: too many SQL variables ({len(args)} > {MAX_BOUND_PARAMS})")
        if any(a is None for a in args):
            raise TypeError("D1_TYPE_ERROR: Type 'undefined' not supported for value 'None'")  # D1 từ chối None khi bind
        return FakeStatement(self._d1, self.sql, args)

    def _execute(self) -> SimpleNamespace:
        self._d1.executed_sql.append(self.sql)
        cur = self._d1.conn.execute(self.sql, self.args)
        rows = [dict(r) for r in cur.fetchall()] if cur.description else []
        return SimpleNamespace(
            results=rows, success=True, meta=SimpleNamespace(changes=max(cur.rowcount, 0), last_row_id=cur.lastrowid)
        )

    async def run(self) -> SimpleNamespace:
        with self._d1.conn:
            return self._execute()

    async def all(self) -> SimpleNamespace:
        return await self.run()

    async def first(self) -> dict | None:
        res = await self.run()
        return res.results[0] if res.results else None


class FakeD1:
    def __init__(self) -> None:
        self.conn = sqlite3.connect(":memory:", check_same_thread=False)
        self.conn.row_factory = sqlite3.Row
        self.conn.execute("PRAGMA foreign_keys = ON")
        self.conn.executescript(MIGRATION.read_text(encoding="utf-8"))
        self.executed_sql: list[str] = []
        self.fail_batch_after: int | None = None  # nổ sau N câu lệnh trong batch (batch là một giao dịch nên được rollback)

    def prepare(self, sql: str) -> FakeStatement:
        return FakeStatement(self, sql)

    async def batch(self, statements: list[FakeStatement]) -> list[SimpleNamespace]:
        with self.conn:
            results = []
            for i, stmt in enumerate(statements):
                if self.fail_batch_after is not None and i >= self.fail_batch_after:
                    raise RuntimeError("D1_ERROR: batch failed")
                results.append(stmt._execute())
            return results
