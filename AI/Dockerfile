# ClaimFlow AI service. Build from the repository root:
#   docker build -f AI/Dockerfile -t claimflow-ai .

FROM python:3.12-slim
RUN pip install --no-cache-dir "uv==0.9.*"
WORKDIR /app
ENV UV_COMPILE_BYTECODE=1 UV_LINK_MODE=copy UV_PROJECT_ENVIRONMENT=/app/.venv
# Dependencies first (cached until the lock file changes), without the dev group.
COPY AI/pyproject.toml AI/uv.lock AI/.python-version ./
RUN uv sync --locked --no-dev --no-install-project
COPY AI/ ./
RUN useradd --system --uid 10001 app
USER app
EXPOSE 8000
CMD ["/app/.venv/bin/uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
