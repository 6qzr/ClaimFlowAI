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

`ClaimFlow.SharedKernel` holds the module contract (`IModule`), the module database pattern
and, later, the shared conventions from `add-platform-foundation`.

## Adding tables to your module (design D9)

Each module has its own database context and its own PostgreSQL schema, named after its route
prefix. `Incidents` (T2) is the worked example.

1. Create `Persistence/<Module>DbContext.cs` deriving from `ModuleDbContext`, with
   `SchemaName` set to your prefix (see `IncidentsDbContext`).
2. Register it in your module's `RegisterServices`:
   `services.AddModuleDbContext<YourDbContext>(configuration, YourDbContext.SchemaName);`
3. Add `DbSet<T>` properties, and one `IEntityTypeConfiguration<T>` class per entity in the same
   project. They are picked up automatically. Names become snake_case.
4. From `src/api`, restore the tool once, then add a migration:

   ```
   dotnet tool restore
   dotnet ef migrations add <Name> --project src/Modules/<YourModuleProject> --startup-project src/ClaimFlow.Api --context <YourDbContext> --output-dir Persistence/Migrations
   ```

5. Run `docker compose up -d --build api` from the repository root. The API applies your
   migration at startup and logs `Schema <prefix> is up to date`.

Never edit another module's context or migrations. The shared tables (`claim`, audit, outbox,
idempotency) live in the `business` schema and change only with T2, T3 and T4's approval.

## Referencing the shared claim tables (task 2.4)

`BusinessDbContext` (in `SharedKernel/Business`) owns six tables in the `business` schema:
`claim`, `claim_component`, `claim_audit_entry`, `outbox_event`, `processed_event` and
`idempotency_record`. `Program.cs` registers it before the modules, so it migrates first and
your foreign keys to `business.claim` always have a table to point at.

To link one of your entities to a claim, call `UseSharedClaimTables()` in your context:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    modelBuilder.UseSharedClaimTables(); // maps claim and claim_component, never migrates them
}
```

Then configure the relationship as usual, for example
`entity.HasOne<Claim>().WithMany().HasForeignKey(e => e.ClaimId)`. Your migration gets the
foreign key but no `CREATE TABLE` for `claim`. Things the database enforces for you:

- `status` and `awaiting_from` accept only the enum names, and `awaiting_from` is set exactly
  when the status is `AwaitingInformation`.
- `reference` must look like `AMN-2026-000123` and is unique.
- `claim_audit_entry` is append-only: a trigger rejects every UPDATE and DELETE, and a claim
  with audit entries cannot be deleted.
- `Version` maps to PostgreSQL's `xmin`, so a stale update throws
  `DbUpdateConcurrencyException`.

## Issuing and checking tokens (task 2.7, part a)

`ClaimFlow.SharedKernel/Auth` holds the one shared token service of design D5. Your module asks it
for a token; the API checks every incoming `Authorization: Bearer <token>` header with the same key.

```csharp
// T1 after a successful OTP, T4 at staff sign-in. Inject TokenService.
var token = tokens.Issue(new TokenRequest(
    Subject: staffId, Role: Roles.DepartmentOfficer, Lifetime: sessionLength, Department: "vehicle_assessment"));
// token.Token goes back to the client, token.ExpiresAt tells it when to sign in again.
```

- The roles are the constants in `Roles`. A token carries exactly one.
- Customer roles must carry a `Scope` (customer ID, or policy ID for policy-only); other roles have none.
  Only department officers carry a `Department` (a department code). Anything else throws.
- You choose the lifetime from your own business rules; the service does not invent one.
- Inside an endpoint, read the caller with `user.FindFirst(TokenClaims.Scope)`, `user.IsInRole(...)`.
- In tests, `factory.CreateClientAs(Roles.Supervisor)` (`TestTokens.cs`) gives a client that sends
  a token for that role; customer tokens get a fixed synthetic scope.

Outside Development the API refuses to start if `Jwt:SigningKey` is missing, still `replace-me`, not
Base64 or shorter than 32 bytes. In Development (tests, `dotnet run`) a missing key is replaced by a
random one, so tokens stop working when the API restarts.

## Protecting endpoints (task 2.7, part b)

Every endpoint needs a valid token (default deny): a request without one gets `401`. Only
`.AllowAnonymous()` opts out; today that is the health checks, and later the sign-in and OTP steps.
On top of that, put the policy of the roles that may call your endpoints on your route group:

```csharp
var queue = endpoints.MapGroup("/queue").RequireAuthorization(Policies.Supervisor);
```

| Policy | Roles |
|---|---|
| `Policies.Customer` | customer-full, customer-policy-only (with a scope) |
| `Policies.Supervisor` | supervisor, senior-supervisor |
| `Policies.DepartmentOfficer` | department-officer (with a department) |
| `Policies.Administrator` | administrator |
| `Policies.ManagementViewer` | management-viewer: put it on GET endpoints only |
| `Policies.AiService` | ai-service |

A token with another role gets `403`. A policy checks the role only; the record check is yours. For
customers, read claims through `db.Claims.VisibleTo(user)` (`ClaimScope`): customer-full sees its
customer's claims, customer-policy-only only its policy's. Answer a missing or out-of-scope record
with `ClaimScope.NotFound()` (`404`, code `not_found`), so a guessed ID reveals nothing.

## Trying the incident draft endpoints (T2 task 1.2)

Until task 2.1 stores real drafts, every `/api/incidents/drafts` endpoint answers with one fixed
sample draft, `6f1c2b9e-0000-4000-8000-0000000000c1` (synthetic data from the T2 design). Any
other draft ID returns `404`. The endpoints need a customer token (part b), and nothing issues one
until T1's OTP step exists, so `IncidentsEndpointTests` shows these calls with a token. With Compose
running, a call without a token shows the refusal:

```
curl.exe -i http://localhost:5080/api/incidents/drafts/6f1c2b9e-0000-4000-8000-0000000000c1
```

It returns `401`. With a customer token the same call returns the summary, and `POST .../confirm`
returns `409` with code `incident_incomplete`. Shapes are in `Endpoints/DraftContracts.cs`.

## Run (from `src/api`)

```
dotnet test ClaimFlow.slnx
dotnet run --project src/ClaimFlow.Api
```

- `GET http://localhost:5080/health/live` returns `200 {"status":"Healthy","checks":[]}`.
- `GET http://localhost:5080/health/ready` returns `503` and names `database` until PostgreSQL
  is configured through `ConnectionStrings__ClaimFlow`. Docker Compose sets it in task 1.4.

Stop the server with `Ctrl+C`.

## JWT Signing Key (Foundation D5)

The JWT signing key is supplied through environment configuration.

### Local Development

1. Copy `.env.example` to `.env` if it does not exist.
2. Generate a cryptographically random 32-byte key and encode it in Base64.
3. Set `JWT_SIGNING_KEY` in the local `.env` file.
4. Docker Compose passes the value to the API as `Jwt__SigningKey`.

Never commit actual signing keys or local `.env` files.

### Key Rotation

1. Generate a new cryptographically random signing key.
2. Replace `JWT_SIGNING_KEY` in the local `.env` file.
3. Recreate the API container using:

   `docker compose up -d --force-recreate api`

4. Once token authentication is implemented, users must sign in
   again because tokens signed with the previous key will no
   longer be valid if only the new key is accepted.

### Limitations

The shared token service, token validation and role authorization
depend on the remaining foundation task 2.7 implementation.

The shared token service uses Jwt:SigningKey with a
Base64-encoded key of at least 32 bytes for HS256,
as agreed during architecture review.
