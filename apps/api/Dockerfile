FROM ghcr.io/astral-sh/uv:python3.11-bookworm-slim

WORKDIR /app
ENV UV_COMPILE_BYTECODE=1 UV_LINK_MODE=copy

# Cài dependency trước để cache layer; bỏ nhóm dev (pytest, ruff) khỏi image chạy.
COPY pyproject.toml uv.lock ./
RUN uv sync --locked --no-install-project --no-dev

COPY app ./app

ENV LEADERBOARD_DB_PATH=/data/leaderboard.db
VOLUME /data
EXPOSE 5080
CMD ["uv", "run", "--no-sync", "uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "5080"]
