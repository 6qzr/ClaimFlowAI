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