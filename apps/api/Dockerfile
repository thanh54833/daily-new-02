FROM ghcr.io/astral-sh/uv:python3.12-bookworm-slim

WORKDIR /app
ENV UV_COMPILE_BYTECODE=1 UV_LINK_MODE=copy

# Cài dependency trước để cache layer; giữ nhóm dev vì uvicorn nằm ở đó (trên main uvicorn ở dependencies chính).
COPY pyproject.toml uv.lock ./
RUN uv sync --locked --no-install-project

COPY app ./app
COPY migrations ./migrations

ENV LEADERBOARD_DB_PATH=/data/leaderboard.db
VOLUME /data
EXPOSE 5080
CMD ["uv", "run", "--no-sync", "uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "5080"]
