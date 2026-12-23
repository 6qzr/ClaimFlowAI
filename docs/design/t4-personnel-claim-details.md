# Personnel Claim Details

Issue: #110

## Features

- Open a claim from the supervisor or department queue.
- Display claim details and incident information.
- Display components and their statuses.
- Display documents and verification results.
- Check access based on the staff role.

## Demo Endpoint

GET /api/personnel/demo/claims/AMN-2026-000123?scenario=supervisor

## Frontend Routes

- /personnel/supervisor
- /personnel/department
- /personnel/claims/AMN-2026-000123?scenario=supervisor

## Sample Output

```json
{
  "claimReference": "AMN-2026-000123",
  "status": "Received",
  "location": "Muscat",
  "description": "Car accident with vehicle damage"
}
```

The full response also includes components and documents.

## Limitations

- Uses sample data only.
- Demo API is available only in Development.
- Staff authentication is not implemented here.
- Document fields are provisional until T3 completes #99.
- Actual document downloads are not included.

## Database

No database changes or migrations are required.

## Verification

- Backend tests.
- Frontend tests.
- Frontend build.
- Manual verification of claim details and navigation.