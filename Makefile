.PHONY: pc dev

API_URL := http://127.0.0.1:5080
WEB_URL := http://127.0.0.1:5173

MSG ?= push code

pc:
	git add -A
	git commit -m "$(MSG)" || true
	git push -u origin HEAD

dev:
	@echo "API $(API_URL)  |  Web $(WEB_URL)"
	@trap 'kill 0' INT TERM EXIT; \
	CORS_ORIGIN=$(WEB_URL) \
		dotnet run --project apps/api/src/Daily.Api --urls $(API_URL) & \
	VITE_API_BASE_URL=$(API_URL) \
		npm --prefix apps/web run dev & \
	wait
