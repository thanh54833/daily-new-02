MSG ?= push code
API_PORT ?= 5080
WEB_PORT ?= 5173
VITE_FLAGS ?=
KILL_PORTS ?= $(API_PORT) $(WEB_PORT) 5090 5174

.PHONY: pc dev dev-worker kills verify verify-api verify-web
pc:
	git add -A
	git commit -m "$(MSG)"
	git push

# Chạy API (FastAPI) và web (Vite) cùng lúc; Ctrl-C dừng cả hai.
# Đổi cổng khi bị chiếm: make dev API_PORT=5090 WEB_PORT=5174
# Đang có dev server Vite khác của dự án: thêm VITE_FLAGS=--bypass-lock
dev:
	@for p in $(API_PORT) $(WEB_PORT); do \
		pid=$$(lsof -tiTCP:$$p -sTCP:LISTEN | head -1); \
		if [ -n "$$pid" ]; then \
			echo "Cổng $$p đang bị PID $$pid chiếm: $$(ps -o command= -p $$pid | cut -c1-110)"; \
			echo "Dừng nó (kill $$pid) hoặc đổi cổng: make dev API_PORT=5090 WEB_PORT=5174 VITE_FLAGS=--bypass-lock"; \
			exit 1; \
		fi; \
	done
	@trap 'trap - INT TERM EXIT; kill 0' INT TERM EXIT; \
	(cd apps/api && uv run uvicorn app.main:app --reload --port $(API_PORT)) & \
	(cd apps/web && API_URL=http://localhost:$(API_PORT) npm run dev -- --port $(WEB_PORT) --strictPort $(VITE_FLAGS)) & \
	wait

# Chạy Worker Cloudflare cục bộ (pywrangler dev): build web, stage sạch, D1 miniflare. Cần Node >= 22.19 trên PATH.
# Đặt LEADERBOARD_REFRESH_TOKEN trong shell nếu muốn dùng POST refresh. Đổi cổng: make dev-worker WORKER_PORT=8788
WORKER_PORT ?= 8787
WORKER_STAGE ?= .worker-stage
dev-worker:
	cd apps/web && npm run build
	apps/api/scripts/stage-worker.sh $(WORKER_STAGE)
	cd $(WORKER_STAGE)/api && uv sync --locked \
		&& { [ -z "$$LEADERBOARD_REFRESH_TOKEN" ] || printf 'LEADERBOARD_REFRESH_TOKEN=%s\n' "$$LEADERBOARD_REFRESH_TOKEN" > .dev.vars; } \
		&& uv run pywrangler d1 migrations apply DB --local \
		&& uv run pywrangler dev --port $(WORKER_PORT)

# Dừng mọi tiến trình đang nghe trên các cổng dev (mặc định 5080 5173 5090 5174).
# Thêm/đổi cổng: make kills KILL_PORTS="5080 5173"
kills:
	@for p in $(KILL_PORTS); do \
		pids=$$(lsof -tiTCP:$$p -sTCP:LISTEN); \
		if [ -n "$$pids" ]; then \
			for pid in $$pids; do echo "Cổng $$p: dừng PID $$pid ($$(ps -o command= -p $$pid | cut -c1-80))"; done; \
			kill $$pids; \
		else \
			echo "Cổng $$p: trống"; \
		fi; \
	done

# Định nghĩa "xong": đúng các lệnh CI chạy. verify-api / verify-web chạy riêng từng app.
verify: verify-api verify-web

verify-api:
	cd apps/api && uv run ruff check && uv run ruff format --check && uv run pytest -q

verify-web:
	cd apps/web && npm run lint && npm test && npm run build && npm run design:check
