# T4 Personnel Contracts

Issue: #100
Owner: T4
Status: Draft

This document describes the personnel queue, workflow transitions
and events using mock data.

## 1. Queue API

GET /api/personnel/queue

- Supervisors see their assigned claims.
- Senior supervisors see all supervisor queues.
- Department officers see their assigned components.

### Staff Roles

The personnel queue uses the same role names as T5:

- `supervisor`
- `senior-supervisor`
- `department-officer`

Administrators cannot access the personnel queue.
Inactive staff cannot access the queue.

### Supervisor Response

```json
[
  {
    "claimReference": "AMN-2026-000123",
    "status": "Received"
  }
]
```

### Department Response

```json
[
  {
    "claimReference": "AMN-2026-000123",
    "componentName": "Own vehicle damage",
    "status": "InDepartment"
  }
]
```

## 2. Claim Transitions

- Received → SupervisorReview: Start reviewing the claim.
- SupervisorReview → DepartmentalProcessing: Forward to department.
- SupervisorReview → AwaitingInformation: Return for more information.
- DepartmentalProcessing → AwaitingInformation: Request more information.
- AwaitingInformation → Previous review status: Resume review.
- DepartmentalProcessing → Resolved: All components are resolved.
- Resolved → Closed: Close the claim.


## 3. Component Transitions

- PendingRouting → InDepartment: Forward to department.
- InDepartment → Approved: Approve the component.
- InDepartment → Rejected: Reject the component.
- InDepartment → AwaitingInformation: Request more information.
- AwaitingInformation → InDepartment: Resume review.
- Approved → Closed: Close the component.
- Rejected → Closed: Close the component.

Direct rejection by department officers requires confirmation.

## 4. Sample Transition

POST /api/personnel/components/{componentId}/transitions

Request:

```json
{
  "action": "Forward",
  "reason": "Documents reviewed"
}
```

Expected response:

```json
{
  "claimStatus": "DepartmentalProcessing",
  "componentStatus": "InDepartment",
  "departmentCode": "vehicle_assessment"
}
```
## 5. Events

- `claim.received`: T3 → T4 and T5.
- `component.routed`: T4 → T5.
- `claim.status_changed`: T4 → T5.
- `claim.documents_requested`: T4 → T5.
- `claim.closed`: T4 → T5.

T5 handles customer notifications.

Example event:

```json
{
  "eventType": "component.routed",
  "claimReference": "AMN-2026-000123",
  "departmentCode": "vehicle_assessment"
}
```

## 6. Rules

- Staff can only access authorized claims.
- The server checks staff identity and permissions.
- Only humans can approve, reject or close claims.
- Invalid transitions are rejected.
- A claim is resolved when all its components are resolved.

## 7. Error Responses

| Code | Meaning |
|---   |---------|
| 400  | Invalid request |
| 401  | Not authenticated |
| 403  | Access denied |
| 404  | Not found or outside the staff scope |
| 409  | Invalid transition |

## 8. Dependencies

- T2 provides claim and component data.
- T3 provides submitted claims and documents.
- T5 provides staff, departments and routing rules.

## 9. Open Questions

- Confirm event fields with T5.
- Confirm submitted claim data with T3.
- Confirm rejection and closure permissions.
- Confirm how information requests are resumed.
- Confirm the final API routes and payloads.

## 10. Limitations

The contracts are proposed and require team agreement.
All examples use synthetic data.
API implementation will be completed in later issues.
No database changes are required.
## 11. Customer Claim Status API

Issue: #198

Allows signed-in customers to view their own submitted
claims, current workflow statuses, and status history.

### Endpoints

| Method and path | Success | Errors |
|---|---|---|
| `GET /api/customer/claims` | 200 — List of submitted claims | 401 |
| `GET /api/customer/claims/{reference}` | 200 — Claim status and history | 401, 404 |

### Claim list response

```json
[
  {
    "reference": "AMN-2026-000001",
    "status": "DepartmentalProcessing",
    "submittedAt": "2026-12-29T08:00:00Z",
    "requiresInformation": false
  }
]
```

### Claim details response

```json
{
  "reference": "AMN-2026-000001",
  "status": "DepartmentalProcessing",
  "submittedAt": "2026-12-29T08:00:00Z",
  "requiresInformation": false,
  "history": [
    {
      "status": "Received",
      "changedAt": "2026-12-29T08:00:00Z"
    },
    {
      "status": "SupervisorReview",
      "changedAt": "2026-12-29T09:00:00Z"
    },
    {
      "status": "DepartmentalProcessing",
      "changedAt": "2026-12-29T10:00:00Z"
    }
  ]
}
```

### Workflow statuses

- Received
- SupervisorReview
- DepartmentalProcessing
- AwaitingInformation
- Resolved
- Closed

### Security and business rules

- A valid customer session is required.
- Customers can access only their own submitted claims.
- Draft claims are excluded.
- Claims belonging to another customer return 404.
- Customers without submitted claims receive an empty list.
- Status history is returned in chronological order.
- Internal staff identities and audit reasons are not exposed.
- RequiresInformation is true when the claim or any
  component is awaiting information.
- Both endpoints are read-only.
- No new database tables or migrations are required.