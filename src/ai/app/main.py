from fastapi import FastAPI

from app import health
from app.config import Settings
from app.modules import all_modules, mount_modules


def create_app(settings: Settings | None = None) -> FastAPI:
    app = FastAPI(title="ClaimFlow AI service", version="0.1.0")
    app.state.settings = settings or Settings()
    app.state.modules = all_modules()
    app.include_router(health.router)
    mount_modules(app, app.state.modules)
    return app


app = create_app()
