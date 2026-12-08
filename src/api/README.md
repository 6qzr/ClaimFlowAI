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

## Run (from `src/api`)

```
dotnet test ClaimFlow.slnx
dotnet run --project src/ClaimFlow.Api
```

- `GET http://localhost:5080/health/live` returns `200 {"status":"Healthy","checks":[]}`.
- `GET http://localhost:5080/health/ready` returns `503` and names `database` until PostgreSQL
  is configured through `ConnectionStrings__ClaimFlow`. Docker Compose sets it in task 1.4.

Stop the server with `Ctrl+C`.
