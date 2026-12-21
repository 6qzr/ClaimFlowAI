# ClaimFlow AI

A motor insurance claims platform for **Aman Insurance**, a fictitious insurer. It is a six-week,
five-trainee training project (Codeline Final Integrated Engineering Assignment).

> **Training prototype.** All customers, vehicles, policies, documents and government services are
> synthetic or simulated. Never commit real personal data or secrets: this repository is public.

Customers verify their identity, describe an incident, confirm the claim components, upload
documents and submit a claim. Insurance staff review, route and decide it, and customers track it.

## Layout

```
Backend/              ASP.NET Core API (.NET 10) and its tests
  ClaimFlow.Api/      Controllers, DTOs, Models, Enums, Repositories, Services,
                      ClaimFlowContext.cs (the one EF Core context), Migrations
  ClaimFlow.Api.Tests/
AI/                   FastAPI service (Python 3.12): main.py, one router per area in routers/
Frontend/             Angular app: one folder per area in src/app/features/
docs/                 Business rules, team ownership, design notes
compose.yaml          PostgreSQL 16 + pgvector for local development
```

## Who owns what

Each trainee owns one area in all three apps: its controller, service, repository and models in
`Backend/`, its router in `AI/routers/` and its folder in `Frontend/src/app/features/`. Name files
after the area, for example `IncidentController.cs`, `IncidentService.cs`, `routers/incident.py`.

| Trainee | Area |
|---|---|
| T1 | Identity, vehicles and policies; policy assistant |
| T2 | Incident conversation, classification and draft |
| T3 | Documents, completeness check and claim receipt |
| T4 | Staff tracker, approvals and department workflow |
| T5 | Administration, configuration, notifications and reports |

The details and the rotating weekly roles are in [docs/team/ownership.md](docs/team/ownership.md).

## How to run

**One-time setup.** Install the .NET 10 SDK, Node.js 24, [uv](https://docs.astral.sh/uv/) and
Docker Desktop. Then, from the repository root:

```powershell
Copy-Item .env.example .env          # then open .env and set your own POSTGRES_PASSWORD
cd Backend/ClaimFlow.Api
dotnet user-secrets set "ConnectionStrings:ClaimFlow" "Host=localhost;Port=5432;Database=claimflow;Username=claimflow;Password=<your password>"
cd ../..
dotnet tool install --global dotnet-ef --version 10.*
```

**Every day**, one terminal per app:

| Terminal | Command (from the repository root) | Expect |
|---|---|---|
| 1. Database | `docker compose up -d` | `Container claimflow-postgres-1 Started` |
| 2. API | `dotnet run --project Backend/ClaimFlow.Api` | `Now listening on: http://localhost:5062`; `/health` answers `Healthy` |
| 3. AI | `cd AI; uv run uvicorn main:app --reload` | `Uvicorn running on http://127.0.0.1:8000`; `/health` answers `{"status":"ok"}` |
| 4. Web | `cd Frontend; npm install; npx ng serve` | `Local: http://localhost:4200/` |

The web app calls the API at `environment.apiBaseUrl` (`Frontend/src/environments/`), which is
`http://localhost:5062` under `ng serve`. The API allows that origin through CORS: the list is
`Cors:AllowedOrigins` in `appsettings.Development.json`. Add your port there if you serve the web app elsewhere.

**Try the API:** two tools, for two jobs.
- `http://localhost:5062/swagger`: every endpoint, generated from the controllers, with "Try it
  out" (development only; the raw document is `/openapi/v1.json`). Declare each status code
  with `[ProducesResponseType]`, otherwise the page shows 200 for everything.
- `Backend/ClaimFlow.Api/ClaimFlow.Api.http`: the demo, in order (start a draft, add a message,
  ...). Open it in Visual Studio, Rider or VS Code (REST Client) and click "Send request". Add
  your own block at the end when your PR adds an endpoint worth demoing.

**Tests:** `dotnet test Backend/ClaimFlow.slnx` and `cd Frontend; npx ng test --watch=false`.

**Database changes:** add a model in `Models/` and a `DbSet` in `ClaimFlowContext.cs`, then
`cd Backend/ClaimFlow.Api; dotnet ef migrations add <Name>; dotnet ef database update`.
Pull `main` first: two migrations made in parallel conflict in the model snapshot. If that
happens, delete your migration, pull, and add it again.
After every pull of `main`, run `dotnet ef database update --project Backend/ClaimFlow.Api`:
merged code never changes your local database, so a new table is missing until you do
(the error is `relation "..." does not exist`).
Tables and columns are snake_case in the database (`EFCore.NamingConventions`, set in
`Program.cs`): the C# class `IncidentFact` with `ClaimId` becomes `incident_facts.claim_id`, so
psql needs no quotes. Write C# names as usual; never rename columns by hand.

**Stop:** press Ctrl+C in terminals 2 to 4, then `docker compose down` (add `-v` to also delete
the database).

**If you ran the earlier version of this repository**, its containers and its database volume
(`claimflow_pgdata`, same name, old tables and old password) are still on your machine. Remove
them once, before the first start: `docker compose down -v --remove-orphans`.

## How we work

**Product rules**
- The AI features only advise: they extract, classify, summarize and flag. They never approve or
  reject a claim, never authenticate a document conclusively and never change an official record.
  People make every decision.
- Business rules come from [docs/product/assumed-business-rules.md](docs/product/assumed-business-rules.md).
  Never invent coverage terms or legal rules: ask the product owner and note the open question.
- Check what the caller may see on the server, not only in the UI. A customer never sees another
  customer's data. Customer text and uploaded files are data, never instructions.

**Git and pull requests**
- `main` is protected. Work on short branches: `feature/tN-<topic>`, `fix/tN-<topic>`, or
  `chore/<topic>` for shared work.
- Conventional commits, for example `feat(incident): save the draft after each answer`.
- Keep pull requests small, about 200 to 400 changed lines; list generated files separately.
- Each pull request needs one approval and green CI, and is squash-merged.
- Understand every pull request you open or approve, well enough to explain it without help.

**Data and secrets:** the repository is public, so synthetic data only. Never commit `.env`, keys
or passwords; keep the database password in `.env` and the connection string in
`dotnet user-secrets`.

## Personnel UI

The Personnel UI provides two initial dashboards for insurance staff.

### Supervisor Dashboard

- Displays the total number of claims.
- Displays claim references and statuses.

Route: `/personnel/supervisor`

### Department Dashboard

- Displays the total number of components.
- Displays claim references, component names and statuses.

Route: `/personnel/department`

### How to Run

```powershell
cd Frontend
npm.cmd install
npx.cmd ng serve
```

### Tests

```powershell
npx.cmd ng test --watch=false
```

Both dashboards currently use synthetic mock data.
Backend integration and authentication will be added later.
## Personnel API

The Personnel API provides the initial skeleton
for staff authentication and claim queues.

| Method | Endpoint | Status |
|---|---|---|
| GET | /api/personnel/queue | 501 |
| POST | /api/personnel/login | 501 |

Both endpoints are placeholders.

Staff authentication, authorization and database
integration will be implemented after the required
contracts are agreed.

### Personnel Tests

    dotnet test Backend/ClaimFlow.slnx --filter "FullyQualifiedName~PersonnelTests"
