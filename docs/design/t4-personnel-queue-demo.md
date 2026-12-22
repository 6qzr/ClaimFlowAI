# Personnel Queue Demo

Issue: #105

## Features

- Assign new claims to the least busy supervisor.
- Filter assignments by staff role.
- Prevent duplicate assignments in mock data.

## Demo Endpoints

- GET /api/personnel/demo/queue?scenario=supervisor
- GET /api/personnel/demo/queue?scenario=senior
- GET /api/personnel/demo/queue?scenario=department

## Tests

dotnet test Backend/ClaimFlow.slnx

## Limitations

- Uses synthetic data only.
- Available only in Development.
- No real staff authentication.
- No database persistence.
- T5 integration and final migration are pending.

## Database Persistence

Claim assignments are stored in the PostgreSQL
`claim_assignments` table.

- Assignments reference an existing claim.
- Duplicate open supervisor assignments are prevented.
- Duplicate open department assignments are prevented.
- Department assignments require a component and department code.
- Assignment types and statuses are stored as text.
- PersonnelRepository supports saving and retrieving assignments.
- The demo endpoint continues to use sample data.

Staff authentication and full workflow integration
will be completed separately.