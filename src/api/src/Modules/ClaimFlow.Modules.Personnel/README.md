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


The queue endpoint uses the shared supervisor authorization
policy introduced in foundation task 2.7b.

### Queue Authorization

The endpoint currently represents the supervisor queue
placeholder, pending final personnel API contracts.

Supported roles:

- Supervisor
- Senior Supervisor

| Request | HTTP Status |
|---|---|
| Missing or invalid token | 401 Unauthorized |
| Authenticated user with an unsupported role | 403 Forbidden |
| Supervisor or Senior Supervisor | 501 Not Implemented |

Department officers require separate department-scoped access.

Role authorization does not yet implement claim-level scope
filtering. Supervisors must eventually see only their own
queues, while senior supervisors may see all queues.

No real claim data is returned by the current endpoint.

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


## Personnel Authentication - Token Integration

Personnel authentication reuses the shared TokenService
introduced in foundation task 2.7a (PR #74).

### Implemented

- Login response DTO.
- Internal PersonnelTokenService.
- Dependency injection registration.
- Token issuance for verified personnel.
- Automated token integration tests.

### Supported Roles

- supervisor
- senior-supervisor
- department-officer

Department officers require a verified department code.
Other personnel roles must not include a department code.

### Security
The token subject is the T5 StaffUser.Id, represented
as a Guid and serialized as a string in the JWT.

The login request contract is deferred until the Day 5
sign-off resolves foundation open question 4.

Staff identity, role and department must come from verified
staff information, not from client-provided role values.

The internal token service must only be called after
successful staff credential validation.

### Verification

From src/api:

    dotnet build ClaimFlow.slnx
    dotnet test ClaimFlow.slnx
    dotnet test ClaimFlow.slnx --filter "FullyQualifiedName~PersonnelAuthTests"

### Pending Dependencies

- T5 staff credential validation contract.
- Final session lifetime rules.
- Public staff sign-in endpoint.
- Personnel claim-level scope filtering.
- Final supervisor and department queue contracts.
- Authorized queue data retrieval.

The queue endpoint remains a safe HTTP 501 placeholder.

