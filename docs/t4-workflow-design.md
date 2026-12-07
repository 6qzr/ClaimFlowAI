
# T4 Design Notes: Personnel Workflow

Issue [#11](https://github.com/6qzr/ClaimFlowAI/issues/11).
Owner: T4. Counterparts: T2, T3 and T5.
Sprint 1, Week 1, Day 2.

Input for the proposed `add-personnel-workflow` OpenSpec change.
The design follows the platform foundation, claim-lifecycle spec and T5 data models.

## 1. Scope

- Supervisor assignment and review.
- Component-level department routing.
- Human decisions and closure.
- Additional information requests.
- Reassignment and escalation.
- Shared transition audit and operational action history.

AI copilot implementation and notification delivery are outside this task.

## 2. Data Ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `claim`, `claim_component` | API | `business` | Shared: T2, T3 and T4 approval |
| `claim_audit_entry` | API | `business` | Shared |
| `idempotency_record` | API | `business` | Shared |
| `outbox_event`, `processed_event` | API | `business` | Shared |
| `staff_user`, `department`, `routing_rule` | API | `admin` | T5 |
| `claim_assignment` | API | `personnel` | T4 |
| `workflow_action` | API | `personnel` | T4 |
| `component_decision` | API | `personnel` | T4 |
| `information_request` | API | `personnel` | T4 |

Following foundation D9, T4 owns its EF Core context, `personnel` schema and migration history.
Table and column names use snake_case.

Shared tables are accessed through the shared business context.
T4 does not create or migrate another module's tables.
Shared claim changes require approval from T2, T3 and T4.

## 3. Workflow Tables

### claim_assignment

Stores supervisor and department assignments.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `claim_id` | uuid | FK, required |
| `component_id` | uuid | FK, nullable |
| `assigned_user_id` | uuid | FK to admin.staff_user, nullable |
| `department_code` | text | FK to admin.department.code, nullable |
| `assignment_type` | text | supervisor or department |
| `status` | text | required |
| `assigned_at` | timestamptz | required |
| `completed_at` | timestamptz | nullable |

Supervisor assignments are claim-level.
Department assignments require a component and department code.
Only one active supervisor assignment per claim and one active department assignment per component are allowed under the proposed single-destination routing model.

Assignment statuses are local work-item states: `pending`, `active`, `completed`, `cancelled`.
They are not claim or component lifecycle statuses.

### workflow_action

Records operational actions that are not lifecycle transitions.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `assignment_id` | uuid | FK, required |
| `actor_id` | uuid | nullable for system actions |
| `actor_role` | text | required |
| `action` | text | assign, reassign or escalate |
| `reason` | text | required |
| `details` | jsonb | assignment change details |
| `correlation_id` | uuid | required |
| `created_at` | timestamptz | required |

This table does not duplicate claim or component transition records.
All lifecycle transitions use `business.claim_audit_entry`.

### component_decision

Stores business decision details, not transition history.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `component_id` | uuid | FK, required |
| `assignment_id` | uuid | FK, required |
| `decided_by` | uuid | FK to admin.staff_user |
| `decision` | text | Approved or Rejected |
| `reason` | text | required |
| `decided_at` | timestamptz | required |

Only authorized humans can record decisions.
Conflicting or duplicate final decisions are prevented.
The component transition itself is recorded in the shared audit trail.

### information_request

Stores additional information requests.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `assignment_id` | uuid | FK, required |
| `requested_by` | uuid | FK to admin.staff_user |
| `description` | text | required |
| `previous_status` | text | required |
| `status` | text | pending, responded or expired |
| `requested_at` | timestamptz | required |
| `due_at` | timestamptz | required |
| `responded_at` | timestamptz | nullable |

The previous review state is retained for resumption.
Expiry and reminders follow BR-WF-05.

## 4. Entity Relationship Diagram

```mermaid
erDiagram
    CLAIM ||--o{ CLAIM_COMPONENT : contains
    CLAIM ||--o{ CLAIM_ASSIGNMENT : has
    CLAIM_COMPONENT o|--o{ CLAIM_ASSIGNMENT : routed
    STAFF_USER o|--o{ CLAIM_ASSIGNMENT : handles
    DEPARTMENT o|--o{ CLAIM_ASSIGNMENT : receives
    CLAIM_ASSIGNMENT ||--o{ WORKFLOW_ACTION : records
    CLAIM_ASSIGNMENT ||--o{ COMPONENT_DECISION : contains
    CLAIM_ASSIGNMENT ||--o{ INFORMATION_REQUEST : requires
    CLAIM_COMPONENT ||--o{ COMPONENT_DECISION : receives
    STAFF_USER ||--o{ COMPONENT_DECISION : decides
    STAFF_USER ||--o{ INFORMATION_REQUEST : requests
    CLAIM ||--o{ CLAIM_AUDIT_ENTRY : tracks
```

## 5. Master Claim Lifecycle

The shared claim-lifecycle spec is the source of truth.
T4 handles the lifecycle from Received onward.

```mermaid
stateDiagram-v2
    state "Supervisor review" as SR
    state "Departmental processing" as DP
    state "Awaiting information" as AI

    [*] --> Received
    Received --> SR: Start review
    SR --> DP: Forward
    SR --> AI: Return
    DP --> AI: Request information
    AI --> SR: Resume previous stage
    AI --> DP: Resume previous stage
    DP --> Resolved: Last human component decision
    Resolved --> Closed: Authorized human
    Closed --> [*]
```

| From | To | Actor |
|---|---|---|
| Received | Supervisor review | Authorized supervisor |
| Supervisor review | Departmental processing | Authorized supervisor |
| Supervisor review | Awaiting information | Authorized supervisor |
| Departmental processing | Awaiting information | Authorized officer |
| Awaiting information | Previous review state | Authorized resume workflow |
| Departmental processing | Resolved | Authorized human completing the last open component |
| Resolved | Closed | Authorized human |

All transitions use the shared transition policy (foundation D1).
Unsupported transitions return `invalid_transition`.

Resolved requires every component to be Approved, Rejected or Closed.
The last authorized human component action triggers master resolution within the same transaction.
The master resolution audit entry identifies that human, not System.

Reassignment and escalation do not automatically change lifecycle states.

## 6. Component Lifecycle

Use exactly the statuses defined by claim-lifecycle.

```mermaid
stateDiagram-v2
    state "Pending routing" as PR
    state "In department" as ID
    state "Awaiting information" as AI

    [*] --> PR
    PR --> ID: Supervisor forwards
    ID --> AI: Request information
    AI --> ID: Resume review
    ID --> Approved: Human approval
    ID --> Rejected: Human rejection
    Approved --> Closed: Human closure
    Rejected --> Closed: Human closure
    Closed --> [*]
```

The component statuses are:

- Pending routing
- In department
- Awaiting information
- Approved
- Rejected
- Closed

No additional lifecycle statuses are introduced.
Direct rejection by an officer remains subject to PO confirmation.

## 7. Roles and Authorization

| Role | Permission |
|---|---|
| Supervisor | Review assigned claims, forward, return, reassign and escalate |
| Senior supervisor | Supervisor permissions across all queues and receive escalations |
| Department officer | Process components routed to their department and perform permitted human decisions |
| Administrator | Configuration only; no claim decisions |
| Management viewer | Read-only reports and dashboards |
| Customer | Track authorized claims and respond to information requests |
| AI service / Copilot | Read-only authorized claim and policy access |

Authorization is enforced by the API using the shared access-roles spec.
Actor identity and role come from the authenticated session.
The AI cannot approve, reject, resolve or close claims or components.
Customers receive simplified status history only, following foundation D7.

## 8. Audit, Transactions and Idempotency

Every claim or component transition uses `business.claim_audit_entry`.

The shared audit records the actor, role, timestamp, previous status, new status, reason and correlation ID.
Audit entries are append-only.

`personnel.workflow_action` records only non-transition assignment operations.

A successful workflow transition saves the state change, shared audit entry and applicable outbox events in one transaction.
Concurrent updates must prevent conflicting decisions and duplicate active assignments.

Following foundation D3:

- `Idempotency-Key` is a client-generated HTTP header.
- `X-Correlation-ID` carries a UUID.
- Keys, request hashes and responses are stored in `business.idempotency_record` for 24 hours.
- Reusing a key with a different body returns `409 idempotency_conflict`.
- System-generated actions do not require client idempotency keys.

Following foundation D4, events use `business.outbox_event`.
Consumers deduplicate using event IDs and `business.processed_event`.
No additional idempotency or outbox tables are introduced.

## 9. Integration Contracts

| Contract | Owner | Consumer |
|---|---|---|
| Claim received event | T3 | T4 |
| Personnel queue and review API | T4 | Personnel UI |
| Workflow transition API | T4 | Personnel UI |
| Customer status API | T4 | Customer UI |
| Routing rules API | T5 | T4 |
| Workflow events | T4 | T5 |

Published API contract: `contracts/openapi/personnel.yaml`.
Event contracts: `contracts/events/`.
Use the shared event envelope from `contracts/events/envelope.schema.json`.

Mocks until Day 20: synthetic received claims, routing fixtures, sample workflow events and mock API responses.
Final endpoint and payload shapes are agreed at Day 5.

### Events

Use the event names proposed in T5's design (#61), subject to counterpart agreement.

| Event | Publisher | Consumer |
|---|---|---|
| `claim.received` | T3 | T4, T5 |
| `claim.documents_requested` | T4 | T5 |
| `claim.status_changed` | T4 | T5 |
| `claim.closed` | T4 | T5 |
| `component.routed` | T4 | T5 |

Customer-facing event payloads include `reporterId` and `claimReference`.
Status notifications use the customer-visible labels from foundation D7.
T5 handles notification delivery.

## 10. Business Rules

Reference `docs/product/assumed-business-rules.md` instead of duplicating rule values.

- BR-WF-01: Submission idempotency.
- BR-WF-02: Supervisor assignment.
- BR-WF-03: Department routing.
- BR-WF-04: Escalation.
- BR-WF-05: Information request deadlines.
- BR-WF-06: Master claim resolution.
- BR-ROLE: Role permissions.
- BR-NOT-01/02: Notifications and deduplication.
- BR-COV-03/06: Uncertain or uncovered components.
- BR-POL-03: Missing applicable policy.
- BR-ID-05: Registry verification warnings.

## 11. Sample Input and Output

Illustrative forwarding request; final route is agreed on Day 5.

Headers:

```http
Idempotency-Key: forward-demo-001
X-Correlation-ID: 55555555-5555-4555-8555-555555555555
```

Request body:

```json
{
  "claimId": "11111111-1111-4111-8111-111111111111",
  "componentId": "22222222-2222-4222-8222-222222222222",
  "action": "Forward",
  "reason": "Documents reviewed"
}
```

Expected output:

```json
{
  "claimReference": "AMN-2026-000123",
  "claimStatus": "Departmental processing",
  "componentStatus": "In department",
  "departmentCode": "vehicle_assessment",
  "assignmentId": "33333333-3333-4333-8333-333333333333",
  "auditId": "44444444-4444-4444-8444-444444444444"
}
```

Expected outbox events: `component.routed` and `claim.status_changed` when the master status changes.
All sample records are synthetic.

## 12. Acceptance Scenarios

- **WHEN** a claim is received **THEN** a supervisor assignment follows BR-WF-02.
- **WHEN** an authorized supervisor forwards a component **THEN** it enters In department and receives a valid department assignment.
- **WHEN** a lifecycle transition succeeds **THEN** a shared audit entry records it.
- **WHEN** an assignment is changed without a lifecycle transition **THEN** only the operational action is recorded.
- **WHEN** an unauthorized user accesses or changes a claim **THEN** access is denied and business state remains unchanged.
- **WHEN** an invalid transition is requested **THEN** the API returns `invalid_transition`.
- **WHEN** one component remains In department **THEN** the master claim is not resolved.
- **WHEN** an authorized human resolves the last open component **THEN** the master becomes Resolved and the audit names that human.
- **WHEN** an AI service requests a decision **THEN** it is denied.
- **WHEN** an identical request is retried within the idempotency window **THEN** no duplicate action or event is created.
- **WHEN** an idempotency key is reused with a different body **THEN** the API returns `409 idempotency_conflict`.
- **WHEN** additional information expires **THEN** work returns to the previous reviewer with a flag.
- **WHEN** AI or notification delivery is unavailable **THEN** manual review and persisted claim data remain available.

## 13. Open Questions

1. (PO) Can department officers reject directly or only recommend rejection? This is PO question 5.
2. (Shared) How should master status represent mixed component review states?
3. (PO, T5) Do exception routing flags override or supplement category routing?
4. (PO) Which authorized human role closes the master claim?
5. (T3) Which customer response contract resumes an information request?
6. (T4, T5) Who detects overdue assignments and information requests?

## 14. Verification and Handoff

Reviewed as a design proposal against foundation D1, D3, D4, D7 and D9, the claim-lifecycle spec and T5 data models (#61).

Requires T2 architecture review and counterpart confirmation before implementation.
No C# implementation or database migration is introduced by this document.
