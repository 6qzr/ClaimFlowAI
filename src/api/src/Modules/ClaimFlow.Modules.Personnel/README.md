# Personnel Module - T4

Issue [#17](https://github.com/6qzr/ClaimFlowAI/issues/17).

## Scope

Initial personnel queue API and database context skeleton.

## Database

- Context: PersonnelDbContext
- Schema: personnel
- Migration: InitialPersonnelSchema
- No database foreign keys to admin.
- Shared business foreign keys follow foundation task 2.4.

## Queue Endpoint

GET /api/personnel/queue

The initial endpoint returns HTTP 501 Not Implemented
until authentication and shared claim data integration
are available.

## Sample Response

```json
{
  "title": "Personnel queue is not ready",
  "status": 501,
  "detail": "Personnel authentication and queue data integration are pending.",
  "code": "personnel_queue_not_ready"
}
```

## Verification

From src/api:

```bash
dotnet build
dotnet test ClaimFlow.slnx --filter "FullyQualifiedName~Personnel"
dotnet run --project src/ClaimFlow.Api
```

## Dependencies

- Foundation 2.4: shared business tables.
- Foundation 2.7: shared token service.
- T5 published module contract.

Personnel sign-in and authorized queue retrieval
will follow the shared foundation dependencies.

No customer data is exposed by the current skeleton.
