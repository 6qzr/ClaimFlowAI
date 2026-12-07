# ClaimFlow AI service (FastAPI, Python 3.12)

A modular FastAPI service. Each trainee owns one package under `app/modules/` and adds routes
to its `router`, mounted at `/api/{prefix}`:

| Package | Owner | Prefix |
|---|---|---|
| `policy_assistant` | T1 | `/api/policy-assistant` |
| `incident_ai` | T2 | `/api/incident-ai` |
| `document_intelligence` | T3 | `/api/document-intelligence` |
| `personnel_copilot` | T4 | `/api/personnel-copilot` |
| `ops_reporting` | T5 | `/api/ops-reporting` |

`app/modules/__init__.py` holds the module contract (`Module`), the Python twin of `IModule`
in the .NET API. The service writes only AI data; business tables belong to the .NET API.

## Run (from `src/ai`)

[uv](https://docs.astral.sh/uv/) installs Python 3.12 and the dependencies:

```
uv sync
uv run pytest
uv run uvicorn app.main:app --reload --port 8000
```

- `GET http://localhost:8000/health/live` returns `200 {"status":"Healthy","checks":[]}`.
- `GET http://localhost:8000/health/ready` returns `503` and names `database` until
  `CLAIMFLOW_AI_DATABASE_URL` points at PostgreSQL
  (`postgresql+asyncpg://claimflow:<password>@localhost:5432/claimflow`). Compose sets it.
- `GET http://localhost:8000/docs` shows the OpenAPI page.

Before a PR: `uv run ruff check .` and `uv run ruff format --check .`.
