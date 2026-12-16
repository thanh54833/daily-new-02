MSG ?= push code
API_PORT ?= 5080
WEB_PORT ?= 5173
VITE_FLAGS ?=
KILL_PORTS ?= $(API_PORT) $(WEB_PORT) 5090 5174

.PHONY: pc dev kills
pc:
	git add -A
	git commit -m "$(MSG)"
	git push

# Chạy API (.NET) và web (Vite) cùng lúc; Ctrl-C dừng cả hai.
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
	(cd apps/api && ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Api --no-launch-profile --urls http://localhost:$(API_PORT)) & \
	(cd apps/web && API_URL=http://localhost:$(API_PORT) npm run dev -- --port $(WEB_PORT) --strictPort $(VITE_FLAGS)) & \
	wait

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
