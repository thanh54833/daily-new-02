#!/usr/bin/env bash
# Dựng thư mục sạch để deploy Worker: wrangler đẩy mọi .py dưới thư mục module gốc (kể cả .venv, .venv-workers, tests),
# nên chỉ đặt entry.py và app/ dưới <dest>/api/worker. Dùng: scripts/stage-worker.sh <dest>
set -euo pipefail
dest="${1:?cần thư mục đích}"
api="$(cd "$(dirname "$0")/.." && pwd)"
web="$api/../web"
rm -rf "$dest"
mkdir -p "$dest/api/worker" "$dest/web"
cp -R "$api/app" "$dest/api/worker/app"
cp "$api/entry.py" "$dest/api/worker/entry.py"
cp -R "$api/migrations" "$dest/api/migrations"
cp "$api/pyproject.toml" "$api/uv.lock" "$api/.python-version" "$dest/api/"
sed 's#"main": "entry.py"#"main": "worker/entry.py"#' "$api/wrangler.jsonc" > "$dest/api/wrangler.jsonc"
if [ -d "$web/dist" ]; then cp -R "$web/dist" "$dest/web/dist"; fi
find "$dest" -name __pycache__ -type d -prune -exec rm -rf {} +
echo "$dest/api"
