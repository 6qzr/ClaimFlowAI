"""Liveness and readiness, with the same response shape as the .NET API."""

import asyncio

from fastapi import APIRouter, Request
from fastapi.responses import JSONResponse
from sqlalchemy import text
from sqlalchemy.ext.asyncio import create_async_engine

from app.config import Settings

router = APIRouter(prefix="/health", tags=["health"])


def _report(checks: list[dict]) -> JSONResponse:
    healthy = all(c["status"] == "Healthy" for c in checks)
    return JSONResponse(
        {"status": "Healthy" if healthy else "Unhealthy", "checks": checks},
        status_code=200 if healthy else 503,
    )


async def check_database(settings: Settings) -> dict:
    """SELECT 1 against PostgreSQL. Never returns exception details."""
    result = {"name": "database", "status": "Unhealthy"}
    if not settings.database_url:
        return result | {"description": "CLAIMFLOW_AI_DATABASE_URL is not configured."}

    engine = create_async_engine(settings.database_url, pool_pre_ping=False)
    try:
        async with asyncio.timeout(settings.database_timeout_seconds):
            async with engine.connect() as connection:
                await connection.execute(text("SELECT 1"))
        return result | {"status": "Healthy", "description": "PostgreSQL reachable."}
    except Exception:  # noqa: BLE001 - any failure means "not ready"
        return result | {"description": "PostgreSQL unreachable."}
    finally:
        await engine.dispose()


@router.get("/live")
async def live() -> JSONResponse:
    """The process is up. Runs no checks, so a database outage never restarts the service."""
    return _report([])


@router.get("/ready")
async def ready(request: Request) -> JSONResponse:
    """Ready for traffic: every dependency answers."""
    return _report([await check_database(request.app.state.settings)])
