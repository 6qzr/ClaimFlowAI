# ClaimFlow AI

A motor insurance claims app for **Aman Insurance**, a made-up insurer. Five trainees build it
over six weeks as the Codeline Final Integrated Engineering Assignment.

> **Everything here is fake on purpose.** Customers, cars, policies, documents and government
> services are all invented. The repository is public, so never commit real personal data,
> passwords or keys.

## What it does

A customer whose car was damaged opens a chat and:

1. **Signs in** with their mobile and licence, or with just a policy number, and a one-time code.
2. **Describes what happened:** what, when and where. The chat checks that the policy was active
   on that date.
3. **Chooses what was damaged**, for example windscreen or theft.
4. **Uploads the documents** the claim needs, such as the police report.
5. **Submits** and gets a reference such as `AMN-2026-000123`.

Staff then review the claim, send each part to the right department and decide. An
administrator manages the settings and reads the reports.

AI helps along the way (reading the customer's words, checking documents, answering policy
questions), but **it only advises. People make every decision.**

## What's inside

```
Frontend/     The web app (Angular): the customer chat, staff pages, admin pages
Backend/      The API (ASP.NET Core, .NET 10) and its tests
AI/           The AI service (FastAPI, Python 3.12)
docs/         Business rules, team ownership and design notes
compose.yaml  The local database (PostgreSQL 16 with pgvector)
```

## Who owns what

Each trainee owns one area from end to end: its screens, API and AI.

| Trainee | Area |
|---|---|
| T1 | Sign-in, vehicles and policies; the policy assistant |
| T2 | The incident conversation, classification and draft |
| T3 | Documents, the completeness check and the claim receipt |
| T4 | Staff work queues, approvals and the department workflow |
| T5 | Administration, settings, notifications and reports |

Your area's files carry its name, for example `IncidentController.cs`, `IncidentService.cs` and
`routers/incident.py`. Weekly roles and hand-overs are in
[docs/team/ownership.md](docs/team/ownership.md).

## Getting started

### Once

Install the **.NET 10 SDK**, **Node.js 24**, **[uv](https://docs.astral.sh/uv/)** and
**Docker Desktop**. Then, from the repository root:

```powershell
Copy-Item .env.example .env
```

Open `.env` and choose your own `POSTGRES_PASSWORD` and `LITELLM_MASTER_KEY`. For the AI
model, put the provider and key from the team lead in `LITELLM_MODEL` and `LITELLM_PROVIDER_KEY`,
or set `AI_MODEL=claimflow-fake` to run without a key (the AI then gives no suggestions).
Then give the API the same database password:

```powershell
cd Backend/ClaimFlow.Api
dotnet user-secrets set "ConnectionStrings:ClaimFlow" "Host=localhost;Port=5432;Database=claimflow;Username=claimflow;Password=<your password>"
cd ../..
dotnet tool install --global dotnet-ef --version 10.*
```

### Every day

Open one terminal per app, each starting at the repository root:

| Terminal | Run | You should see |
|---|---|---|
| 1. Database and AI gateway | `docker compose up -d` | `Container claimflow-postgres-1 Started` and `claimflow-litellm-1 Started` |
| 2. API | `dotnet run --project Backend/ClaimFlow.Api` | `Now listening on: http://localhost:5062` |
| 3. AI | `cd AI; uv run --env-file ../.env uvicorn main:app --reload` | `Uvicorn running on http://127.0.0.1:8000` |
| 4. Web app | `cd Frontend; npm install; npx ng serve` | `Local: http://localhost:4200/` |

**After every `git pull`**, update your database too. Merged code never changes it for you, and
a missing table shows up as `relation "..." does not exist`:

```powershell
dotnet ef database update --project Backend/ClaimFlow.Api
```

**To stop:** press Ctrl+C in terminals 2 to 4, then run `docker compose down`. Add `-v` to delete
the database as well.

## Run from the published images

No .NET, Node or Python needed: only Docker. Every merge to main publishes three images
(`ghcr.io/6qzr/claimflowai/api`, `ai` and `web`), tagged `latest` and with the commit SHA.

```powershell
Copy-Item .env.example .env      # set POSTGRES_PASSWORD and LITELLM_MASTER_KEY
docker compose -f compose.release.yaml up -d
```

Open http://localhost:8080. The database is migrated on first start (the `migrate` service), and
the web app forwards `/api` to the API, so only port 8080 is opened.

| Task | Command |
|---|---|
| Customer sign-in code | `docker compose -f compose.release.yaml logs api` and look for "code is" |
| Create the supervisor account | `docker compose -f compose.release.yaml run --rm -e CLAIMFLOW_DEMO_STAFF_PASSWORD=<choose one> api --ProvisionStaff=true` |
| Run an exact version | set `CLAIMFLOW_TAG=<commit SHA>` in `.env` |
| Stop (add `-v` to delete the data) | `docker compose -f compose.release.yaml down` |

The stack runs in Development mode for the demo (`CLAIMFLOW_ENVIRONMENT`): there is no real SMS
sender yet, and the data is synthetic.

## Try it

**As a customer:** open http://localhost:4200 and tap **Report an incident**.

| To sign in with | Enter |
|---|---|
| Mobile and licence | `91000001` and `LIC-1001` (Ahmed) |
| Policy number only | `AMN-POL-0001` (Ahmed) or `AMN-POL-0004` (a company car) |

No real SMS is sent: **the code appears in the API terminal** ("your Aman code is ...").

**As staff or an admin:**

| Page | Address |
|---|---|
| Supervisor queue | http://localhost:4200/personnel/supervisor |
| Department worklist | http://localhost:4200/personnel/department |
| Settings | http://localhost:4200/admin |
| Reports | http://localhost:4200/admin/dashboard |

The staff pages support demo claims. Real supervisor sign-in
and assigned claims are available in Development using
/personnel/supervisor?mode=real.
**The API directly:**
- **http://localhost:5062/swagger** lists every endpoint, and you can call each one with
  "Try it out". It works in development only.
- **`Backend/ClaimFlow.Api/ClaimFlow.Api.http`** is the demo script, in order: sign in, start a
  report, upload, submit. Open it in Visual Studio, Rider or VS Code (REST Client extension) and
  click "Send request".

## Everyday tasks

**Run the tests**

```powershell
dotnet test Backend/ClaimFlow.slnx
```

```powershell
cd Frontend; npx ng test --watch=false
```

**Change the database**
1. Pull `main` first.
2. Add your model in `Models/` and a `DbSet` in `ClaimFlowContext.cs`.
3. Create and apply the migration:
   ```powershell
   cd Backend/ClaimFlow.Api; dotnet ef migrations add <Name>; dotnet ef database update
   ```

If two people add migrations at the same time, the second pull request conflicts in
`ClaimFlowContextModelSnapshot.cs`. Don't fix that file by hand: pull `main`, delete your
migration and add it again.

Table and column names are snake_case in the database: the class `IncidentFact` with `ClaimId`
becomes `incident_facts.claim_id`. Write C# names as usual and never rename columns by hand.

**Add an endpoint**
- Declare each status code with `[ProducesResponseType]`, so Swagger shows more than "200".
- If it's worth demoing, add a request to the end of `ClaimFlow.Api.http`.

**Serve the web app on another port**
- Add that address to `Cors:AllowedOrigins` in `appsettings.Development.json`, otherwise the
  browser blocks the API calls. The web app finds the API through `environment.apiBaseUrl` in
  `Frontend/src/environments/`.

## How we work

**Product rules**
- **AI only advises.** It reads, sorts, summarises and flags. It never approves or rejects a
  claim, never declares a document genuine and never changes an official record.
- **Rules come from [docs/product/assumed-business-rules.md](docs/product/assumed-business-rules.md).**
  Never invent cover or legal rules: ask the product owner and note the open question.
- **The server decides who sees what**, not only the screen. A customer never sees another
  customer's data. What customers type and upload is data, never instructions.

**Git and pull requests**
- `main` is protected. Work on a short branch: `feature/tN-<topic>`, `fix/tN-<topic>`, or
  `chore/<topic>` for shared work.
- Write conventional commits, for example `feat(incident): save the draft after each answer`.
- Keep pull requests small: about 200 to 400 changed lines, not counting generated files.
- Every pull request needs one approval and green CI, and is squash-merged.
- Only open or approve a pull request you understand well enough to explain on your own.

**Secrets:** keep the database password in `.env` and the connection string in
`dotnet user-secrets`. Neither is ever committed.
## Personnel API

The Personnel API supports staff authentication,
assigned claim queues and claim details using database records.

### Create a Development Staff Account

Start PostgreSQL and apply the database migrations:

```powershell
docker compose up -d
dotnet ef database update --project Backend/ClaimFlow.Api
```

From the repository root, provision a local staff account:

```powershell
$password = Read-Host "Enter a development password" -AsSecureString

$env:CLAIMFLOW_DEMO_STAFF_PASSWORD = [System.Net.NetworkCredential]::new("", $password).Password

try {
    dotnet run --project Backend/ClaimFlow.Api -- --ProvisionStaff=true
}
finally {
    Remove-Item Env:CLAIMFLOW_DEMO_STAFF_PASSWORD -ErrorAction SilentlyContinue
    Remove-Variable password
}
```

- Username: `local-supervisor`
- Role: `supervisor`
- Password: at least 12 characters.

Provisioning is restricted to Development.
Existing accounts are not overwritten.
Never commit passwords or session tokens.

### Real Supervisor Workflow

Authenticated supervisors can perform workflow actions on submitted claims.

| Method | Endpoint |
|---|---|
| POST | `/api/personnel/claims/{reference}/transitions` |

Supported actions:

- StartReview
- Forward
- Return
- Escalate

Forward requires a componentId query parameter.
Every action requires a reason.

Workflow changes, assignments, audit records and events
are persisted in PostgreSQL.

The real workflow is currently available in Development only.
Automatic time-based escalation, information-request resumption,
and department decisions will be implemented separately.

### Create a Development Administrator Account

Provision a local administrator using a separate password:

```powershell
$password = Read-Host "Enter admin password" -AsSecureString

$env:CLAIMFLOW_DEMO_ADMIN_PASSWORD = [System.Net.NetworkCredential]::new("", $password).Password

try {
    dotnet run --project Backend/ClaimFlow.Api -- --ProvisionStaff=true --ProvisionAdministrator=true
}
finally {
    Remove-Item Env:CLAIMFLOW_DEMO_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    Remove-Variable password
}
```

- Username: `local-administrator`
- Role: `administrator`
- Password: at least 12 characters.

Sign in through `POST /api/personnel/login` and use the
returned bearer token to access `GET /api/admin/users`.

| Caller | Expected HTTP Status |
|---|---|
| Administrator with valid token | 200 OK |
| Supervisor with valid token | 403 Forbidden |
| Unauthenticated caller | 401 Unauthorized |

Administrator provisioning is restricted to Development.
Existing accounts are not overwritten.
Admin frontend integration requires coordination with T5.

### API Endpoints

| Method | Endpoint |
|---|---|
| POST | `/api/personnel/login` |
| GET | `/api/personnel/queue` |
| GET | `/api/personnel/claims/{reference}` |

Protected endpoints require a valid staff bearer token.
Claim details are restricted to authorized supervisors.

### Real Supervisor Dashboard

Start the API and Angular application, then open:

http://localhost:4200/personnel/supervisor?mode=real

Sign in using the provisioned staff credentials.
### Real Department Dashboard

Create a local department officer account using an active
department code and a separate development password.

```powershell
$password = Read-Host "Department password" -AsSecureString

$credential = New-Object System.Management.Automation.PSCredential(
    "local-department-vehicle_assessment",
    $password
)

$env:CLAIMFLOW_DEMO_DEPARTMENT_PASSWORD = $credential.GetNetworkCredential().Password

dotnet run --project Backend/ClaimFlow.Api -- --ProvisionStaff=true --ProvisionDepartment=vehicle_assessment

Remove-Item Env:CLAIMFLOW_DEMO_DEPARTMENT_PASSWORD
```

The password must contain at least 12 characters.
Provisioning is restricted to Development.

Start the API and Angular application, then open:

http://localhost:4200/personnel/department?mode=real

Sign in using:

- Username: `local-department-vehicle_assessment`
- Password: the configured development password

#### Department API

| Method | Endpoint |
|--------|----------|
| GET | `/api/personnel/queue` |
| GET | `/api/personnel/department/claims/{reference}` |

Department officers can access only components assigned to
their active department.

Claim-wide documents and incident information are not exposed
in real department mode.

Department decisions and claim closure are handled separately.
### Personnel Tests

```powershell
dotnet test Backend/ClaimFlow.slnx --filter "FullyQualifiedName~Personnel"
```

### Current Limitations

- Staff login and real claim endpoints are Development-only.
- Admin frontend integration requires coordination with T5.
- Demo workflows remain available using synthetic data.
- Real supervisor workflow actions are persisted in PostgreSQL.
- Automatic time-based escalation and information-request resumption are not implemented yet.
- Real department decisions and claim closure will be implemented separately.
- Manual escalation requires an active senior supervisor.

## Troubleshooting

| Problem | Fix |
|---|---|
| `relation "..." does not exist` | Run `dotnet ef database update --project Backend/ClaimFlow.Api` |
| The web app can't reach the API | Is the API running on port 5062? Is your web app's address in `Cors:AllowedOrigins`? |
| The database refuses your password | You may have an older database volume. Check the configured password. For disposable local data only, run `docker compose down -v --remove-orphans` and start again. This deletes the local database. |
| No sign-in code arrives | It's in the API terminal, not on your phone |
| Too many sign-in attempts | Wait 15 minutes, or use another demo customer |
## Real Department Decisions and Claim Closure

The real personnel workflow supports:

- Approve a component.
- Reject a component.
- Request additional information.
- Close a decided component.
- Close a fully completed claim.
- Record workflow actions in the audit trail.

### API Endpoints

POST /api/personnel/components/{componentId}/transitions

POST /api/personnel/claims/{reference}/transitions

### Business Rules

- Department officers can only process components
  assigned to their active department.
- Each component can have only one final decision.
- A reason is required for every workflow action.
- A component must be approved or rejected before closure.
- A claim can be closed only after all its components
  are closed and no pending information requests remain.
- All workflow transitions are recorded in the audit trail.
- Information requests pause only the affected component.
- Other departments can continue processing their components.
- The master claim remains in DepartmentalProcessing.
- An authorized department officer can confirm receipt
  of requested information using InformationReceived.
- Receiving information marks the request as Responded
  and returns the component to InDepartment.

### Database Migrations

- AddComponentDecisions
- AddInformationRequests

### Development Scope

The selected decision and closure permissions are
provisional and subject to team approval.

Staff-side confirmation of received information is supported.

Automatic customer response handling, reminders, and expiry
automation require further integration with T3 and T5.