# T4 Supervisor Transitions

Issue: #115

## Features

- Start reviewing a received claim.
- Forward claim components to the appropriate department.
- Return claims for additional information.
- Escalate claims to the senior supervisor.
- Update supervisor and department queues.
- Record workflow actions and reasons in memory.

## Acceptance Criteria

- Supervisors can only perform actions on their assigned claims.
- Invalid actions and transitions are rejected.
- Forwarded components appear in the department queue.
- Returned claims move to AwaitingInformation.
- Escalation changes responsibility without changing the claim lifecycle status.
- Duplicate component forwarding is prevented.
- Every action requires a reason.

## Demo API

`POST /api/personnel/demo/claims/{reference}/transitions`

Sample request:

```json
{
  "action": "Forward",
  "reason": "Documents reviewed"
}
```

The Forward action requires a componentId query parameter and a claim that is already under review.

Sample response:

```json
{
  "claimReference": "AMN-2026-000123",
  "action": "Forward",
  "claimStatus": "DepartmentalProcessing",
  "componentStatus": "InDepartment",
  "departmentCode": "vehicle_assessment",
  "isEscalated": false
}
```

## Frontend

- Supervisor Dashboard
- Senior Supervisor Dashboard
- Claim Details workflow actions
- Department Dashboard

## Verification

- Backend service tests.
- Backend controller tests.
- Frontend component tests.
- Manual verification of workflow actions.

## Limitations

- Uses sample data only.
- Demo endpoints are available only in Development.
- Workflow changes are stored in memory and reset when the API restarts.
- Real staff authentication, routing rules, persistent audit records and workflow event integration are not included.

## Database

No database migration is required for the demo implementation.