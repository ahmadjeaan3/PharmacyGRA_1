from fastapi.testclient import TestClient

from app.config import settings
from app.main import app


def _headers() -> dict[str, str]:
    key = settings.service_api_key.get_secret_value() if settings.service_api_key else ""
    return {"X-API-Key": key} if key else {}


def test_search_requires_configured_service_key():
    configured_key = (
        settings.service_api_key.get_secret_value()
        if settings.service_api_key is not None
        else ""
    )
    if not configured_key:
        return

    with TestClient(app) as client:
        response = client.post("/api/search", json={"query": "aspirin", "limit": 3})

    assert response.status_code == 401


def test_exact_and_keyboard_searches_work():
    with TestClient(app) as client:
        exact = client.post(
            "/api/search",
            headers=_headers(),
            json={"query": "aspirin", "limit": 3},
        )
        keyboard = client.post(
            "/api/search",
            headers=_headers(),
            json={"query": "hsfdvdk", "limit": 3},
        )

    assert exact.status_code == 200
    assert exact.json()["status"] == "exact"
    assert exact.json()["matches"][0]["name"] == "Aspirin"
    assert keyboard.status_code == 200
    assert keyboard.json()["status"] == "keyboard_mismatch"
    assert keyboard.json()["keyboard_matches"][0]["name"] == "Aspirin"


def test_random_query_does_not_return_false_suggestions():
    with TestClient(app) as client:
        response = client.post(
            "/api/search",
            headers=_headers(),
            json={"query": "xyzxyzxyz", "limit": 3},
        )

    assert response.status_code == 200
    assert response.json()["status"] == "no_match"
    assert response.json()["matches"] == []


def test_official_arabic_name_resolves_to_catalog_family():
    with TestClient(app) as client:
        response = client.post(
            "/api/search",
            headers=_headers(),
            json={"query": "باراسيتامول", "limit": 3},
        )

    assert response.status_code == 200
    assert response.json()["status"] == "exact"
    assert response.json()["matches"][0]["name"] == "Paracetamol"
