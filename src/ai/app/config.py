from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Configuration from environment variables. Secrets never have defaults."""

    model_config = SettingsConfigDict(env_prefix="CLAIMFLOW_AI_")

    # SQLAlchemy async URL, e.g. postgresql+asyncpg://user:password@postgres:5432/claimflow
    database_url: str | None = None
    database_timeout_seconds: float = 3.0
