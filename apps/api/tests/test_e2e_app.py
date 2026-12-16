from fastapi.testclient import TestClient

from tests import e2e_app


def test_e2e_app_serves_seeded_board_after_authorized_refresh():
    with TestClient(e2e_app.app) as client:
        denied = client.post("/api/leaderboards/e2e/refresh")
        ok = client.post("/api/leaderboards/e2e/refresh", headers={"Authorization": f"Bearer {e2e_app.TOKEN}"})
        card = client.get("/api/leaderboards").json()[0]
    assert denied.status_code == 403
    assert ok.status_code == 200
    assert card["sourceId"] == "e2e"
    assert card["title"] == "Bảng E2E"
    assert card["state"] == "ok"
    assert [e["name"] for e in card["entries"]] == ["Model A", "Model B"]
