# ClaimFlow API (.NET 10)

A modular ASP.NET Core API. Each trainee owns one module under `src/Modules/` and maps routes
under `/api/{prefix}`:

| Module | Owner | Prefix |
|---|---|---|
| `ClaimFlow.Modules.Identity` | T1 | `/api/identity` |
| `ClaimFlow.Modules.Incidents` | T2 | `/api/incidents` |
| `ClaimFlow.Modules.Documents` | T3 | `/api/documents` |
| `ClaimFlow.Modules.Personnel` | T4 | `/api/personnel` |
| `ClaimFlow.Modules.Administration` | T5 | `/api/admin` |

`ClaimFlow.SharedKernel` holds the module contract (`IModule`) and, later, the shared
conventions from `add-platform-foundation`.

## Run (from `src/api`)

```
dotnet test ClaimFlow.slnx
dotnet run --project src/ClaimFlow.Api
```

- `GET http://localhost:5080/health/live` returns `200 {"status":"Healthy","checks":[]}`.
- `GET http://localhost:5080/health/ready` returns `503` and names `database` until PostgreSQL
  is configured through `ConnectionStrings__ClaimFlow`. Docker Compose sets it in task 1.4.

Stop the server with `Ctrl+C`.
