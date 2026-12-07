from fastapi.testclient import TestClient

from app.config import Settings
from app.main import create_app

# Nothing listens on port 1, so the database check fails fast.
UNREACHABLE = "postgresql+asyncpg://claimflow:unused@127.0.0.1:1/claimflow"


def client(database_url: str | None) -> TestClient:
    return TestClient(create_app(Settings(database_url=database_url, database_timeout_seconds=1)))


def test_liveness_is_healthy_when_database_is_unreachable():
    response = client(UNREACHABLE).get("/health/live")

    assert response.status_code == 200
    assert response.json() == {"status": "Healthy", "checks": []}


def test_readiness_is_unhealthy_and_names_the_database_when_unreachable():
    response = client(UNREACHABLE).get("/health/ready")

    assert response.status_code == 503
    assert response.json()["checks"] == [
        {"name": "database", "status": "Unhealthy", "description": "PostgreSQL unreachable."}
    ]


def test_readiness_is_unhealthy_when_database_is_not_configured():
    response = client(None).get("/health/ready")

    assert response.status_code == 503
    assert response.json()["checks"][0]["description"] == (
        "CLAIMFLOW_AI_DATABASE_URL is not configured."
    )
