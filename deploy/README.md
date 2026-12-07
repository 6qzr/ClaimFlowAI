# Local environment (Docker Compose)

`compose.yaml` here defines the ClaimFlow services; the `compose.yaml` at the repository root
includes it and loads `.env`, so every command runs from the root without extra flags. It holds
every service of `add-platform-foundation` task 1.4, each with a health check.

| Service | Image or build | Host port | Healthy when |
|---|---|---|---|
| `postgres` | `pgvector/pgvector:pg16` | `POSTGRES_PORT` (5432) | `pg_isready` succeeds |
| `api` | `src/api/Dockerfile` | `API_PORT` (5080) | `/health/ready` returns 200 (it can reach PostgreSQL) |
| `ai` | `src/ai/Dockerfile` | `AI_PORT` (8000) | `/health/ready` returns 200 (it can reach PostgreSQL) |
| `web` | `src/web/Dockerfile` | `WEB_PORT` (4200) | nginx answers `/health` |
| `litellm` | LiteLLM 1.112.2 (pinned digest) | `LITELLM_PORT` (4000) | `/health/liveliness` answers (no model call) |
| `n8n` | `docker.n8n.io/n8nio/n8n:3.4.4` | `N8N_PORT` (5678) | `/healthz` answers |

**LiteLLM** exposes three aliases from `litellm/config.yaml`: `claimflow-chat`,
`claimflow-vision` and `claimflow-embedding`. Services call only these names, with
`LITELLM_MASTER_KEY` as the bearer key. The provider models behind them (`LLM_*_MODEL` in
`.env`) are not chosen yet, and real calls need a real `OPENAI_API_KEY`.

**n8n** keeps its data in the `n8n_data` volume. The first visit to http://localhost:5678 asks
you to create a local owner account. Workflows are exported to `n8n/` (T5).

## Run (from the repository root)

```
Copy-Item .env.example .env        # once; then set POSTGRES_PASSWORD in .env
docker compose up -d --build
docker compose ps
```

`ps` shows every service as `(healthy)` after about 20 seconds. Then
`curl.exe http://localhost:5080/health/ready` returns `{"status":"Healthy",...}` with the
`database` check `Healthy`.

## Run the API from your IDE against the Compose database

Start only PostgreSQL, then point the API at it (PowerShell):

```
docker compose up -d postgres
$env:ConnectionStrings__ClaimFlow = "Host=localhost;Port=5432;Database=claimflow;Username=claimflow;Password=<your password>"
dotnet run --project src/api/src/ClaimFlow.Api
```

## Stop and clean up

```
docker compose down        # stop; the data volume is kept
docker compose down -v     # stop and delete the database volume
```

The database is created on first start, and `postgres/init/` runs only then (it enables the
`vector` extension). After changing those scripts, recreate the volume with `down -v`.
