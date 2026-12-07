
# T4 Design Notes: Personnel Workflow

Issue [#11]
Owner: T4. Counterparts: T2, T3 and T5.
Sprint 1, Week 1, Day 2.

Input for the proposed `add-personnel-workflow` OpenSpec change.
The design follows the platform foundation, claim-lifecycle specification and T5 data models.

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

Following foundation D9, T4 owns its EF Core context, `personnel` schema and migration history. Table and column names use snake_case.

Shared tables are accessed through the shared business context. Changes to `claim` and `claim_component` require approval from T2, T3 and T4.

Personnel migrations must not depend on Administration migrations. References to T5-owned entities are stored as plain values and validated through authorized T5 APIs, without database foreign keys to the `admin` schema.

Foreign keys to shared business tables are permitted because the shared context migrates first.

## 3. Workflow Tables

### claim_assignment

Stores supervisor and department assignments.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `claim_id` | uuid | FK to business.claim, required |
| `component_id` | uuid | FK to business.claim_component, nullable |
| `assigned_user_id` | uuid | Plain staff reference, nullable |
| `department_code` | text | Plain department reference, nullable |
| `assignment_type` | text | supervisor or department |
| `status` | text | required |
| `assigned_at` | timestamptz | required |
| `completed_at` | timestamptz | nullable |

Supervisor assignments are claim-level and have no component ID.

Department assignments require a non-null component ID and department code.

Assignment statuses are local work-item states: `pending`, `active`, `completed`, `cancelled`. They are not claim or component lifecycle statuses.

Staff and department references are validated through T5's authorized APIs:
- `GET /api/admin/users`
- `GET /api/admin/routing-rules`

Invalid or inactive references must be rejected. If validation is unavailable, the assignment is deferred without losing the received claim.

The referenced component must belong to the specified claim.

### workflow_action

Records operational actions that are not lifecycle transitions.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `claim_id` | uuid | FK to business.claim, required |
| `assignment_id` | uuid | FK to personnel.claim_assignment, nullable |
| `actor_id` | uuid | Plain actor reference, nullable for system actions |
| `actor_role` | text | required |
| `action` | text | assign, reassign or escalate |
| `reason` | text | required |
| `details` | jsonb | Assignment change details |
| `correlation_id` | uuid | required |
| `created_at` | timestamptz | required |

The claim ID is required. The assignment ID is nullable because BR-WF-04 permits escalation of unassigned claims.

When an assignment ID is present, it must belong to the specified claim.

System-generated escalation actions may have no actor ID. Human actor identity comes from the authenticated session.

This table records non-transition operations only. All claim and component transitions use `business.claim_audit_entry`.

### component_decision

Stores human business decisions, not lifecycle transition history.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `component_id` | uuid | FK to business.claim_component, required |
| `assignment_id` | uuid | FK to personnel.claim_assignment, required |
| `decided_by` | uuid | Plain staff reference, required |
| `decision` | text | Approved or Rejected, using the shared enum contract |
| `reason` | text | required |
| `decided_at` | timestamptz | required |

Only authorized humans can record decisions.

The assignment must refer to the specified component.

Decision values must follow the shared enum definitions in `contracts/openapi/common.yaml` when published. No independent decision enum will be introduced.

A unique index on `component_id` prevents duplicate or conflicting final decisions.

The component transition is recorded in the shared audit trail.

### information_request

Stores requests for additional customer information.

| Column | Type | Constraint |
|---|---|---|
| `id` | uuid | PK |
| `assignment_id` | uuid | FK to personnel.claim_assignment, required |
| `requested_by` | uuid | Plain staff reference, required |
| `description` | text | required |
| `previous_status` | text | required |
| `status` | text | pending, responded or expired |
| `requested_at` | timestamptz | required |
| `due_at` | timestamptz | required |
| `responded_at` | timestamptz | nullable |

The previous review state is retained for resumption and follows the shared lifecycle values.

Expiry and reminders follow BR-WF-05.

### Database Constraints

The following indexes will be implemented through T4's EF Core migrations in the personnel schema.

```sql
CREATE UNIQUE INDEX ux_active_supervisor_assignment
ON personnel.claim_assignment (claim_id)
WHERE assignment_type = 'supervisor'
AND status IN ('pending', 'active');

CREATE UNIQUE INDEX ux_active_department_assignment
ON personnel.claim_assignment (component_id)
WHERE assignment_type = 'department'
AND status IN ('pending', 'active');

CREATE UNIQUE INDEX ux_component_decision
ON personnel.component_decision (component_id);
```

These constraints prevent multiple active assignments and duplicate final decisions, including concurrent requests.

Department assignments must have a non-null component ID and department code. Supervisor assignments must have a null component ID. These requirements will be enforced through database check constraints.

Workflow transactions must serialize lifecycle updates for the same claim, using a shared claim-row lock or an agreed concurrency mechanism, so concurrent component decisions cannot produce inconsistent master claim states.

A uniqueness violation must roll back the transaction and return a structured conflict response.

These SQL statements describe the proposed design. Actual migrations will follow the approved OpenSpec change.

## 4. Entity Relationship Diagram

```mermaid
erDiagram
    CLAIM ||--o{ CLAIM_COMPONENT : contains
    CLAIM ||--o{ CLAIM_ASSIGNMENT : has
    CLAIM ||--o{ WORKFLOW_ACTION : tracks
    CLAIM_COMPONENT o|--o{ CLAIM_ASSIGNMENT : routed
    CLAIM_ASSIGNMENT o|--o{ WORKFLOW_ACTION : records
    CLAIM_ASSIGNMENT ||--o{ COMPONENT_DECISION : contains
    CLAIM_ASSIGNMENT ||--o{ INFORMATION_REQUEST : requires
    CLAIM_COMPONENT ||--o| COMPONENT_DECISION : receives
    CLAIM ||--o{ CLAIM_AUDIT_ENTRY : tracks
```

Staff and department references are logical relationships validated through T5 APIs, not database foreign keys.

The personnel schema has no migration dependency on the admin schema.

## 5. Master Claim Lifecycle

The shared claim-lifecycle specification is the source of truth. T4 handles the lifecycle from Received onward.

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

The last authorized human component action triggers master resolution within the same transaction. The master resolution audit entry identifies that human, not System.

Reassignment and escalation do not automatically change lifecycle states.

## 6. Component Lifecycle

Use exactly the statuses defined by the shared claim-lifecycle specification.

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

No additional lifecycle statuses are introduced.

Shared enum serialization follows `contracts/openapi/common.yaml`.

Direct rejection by a department officer remains subject to product-owner confirmation.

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

Authorization is enforced by the API using the shared access-roles specification.

Actor identity and role come from the authenticated session.

Staff references must be validated through T5's authorized user API.

The AI cannot approve, reject, resolve or close claims or components.

Customers receive simplified status history only, following foundation D7.

## 8. Audit, Transactions and Idempotency

Every claim or component transition uses `business.claim_audit_entry`.

The shared audit records actor, role, timestamp, previous status, new status, reason and correlation ID. Audit entries are append-only.

`personnel.workflow_action` records only non-transition assignment operations.

A successful workflow operation saves applicable state changes, audit records, assignment or decision changes and outbox events atomically.

Concurrency protection uses the database constraints defined in Section 3 and shared lifecycle concurrency control.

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
| Staff validation API | T5 | T4 |
| Routing rules API | T5 | T4 |
| Workflow events | T4 | T5 |

Published API contract: `contracts/openapi/personnel.yaml`.

Event contracts: `contracts/events/`.

Use the shared envelope from `contracts/events/envelope.schema.json`.

T4 consumes T5's `GET /api/admin/users` and `GET /api/admin/routing-rules` contracts for staff validation and department routing. Required service permissions and response shapes must be agreed with T5.

Mocks until Day 20: synthetic received claims, staff fixtures, routing fixtures, sample workflow events and mock API responses.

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

Status notifications use customer-visible labels from foundation D7.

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

Illustrative forwarding request; final route and enum serialization are agreed on Day 5.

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

- **WHEN** Personnel migrations run before Administration migrations **THEN** no admin-schema foreign key dependency causes failure.
- **WHEN** a claim is received **THEN** a supervisor assignment follows BR-WF-02.
- **WHEN** an authorized supervisor forwards a component **THEN** it enters In department and receives a valid department assignment.
- **WHEN** staff or department validation fails **THEN** no invalid assignment is created.
- **WHEN** T5 validation is unavailable **THEN** assignment is deferred and the claim remains persisted.
- **WHEN** an unassigned claim exceeds the escalation threshold **THEN** an escalation action records its claim ID and a null assignment ID.
- **WHEN** concurrent requests create active supervisor assignments for the same claim **THEN** the database permits only one.
- **WHEN** concurrent requests create active department assignments for the same component **THEN** the database permits only one.
- **WHEN** concurrent requests attempt conflicting final component decisions **THEN** the unique index prevents duplication.
- **WHEN** a lifecycle transition succeeds **THEN** a shared audit entry records it.
- **WHEN** an assignment changes without a lifecycle transition **THEN** only the operational action is recorded.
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
2. (Day 5) How should master status represent mixed component review states?
3. (PO, T5) Do exception routing flags override or supplement category routing?
4. (PO) Which authorized human role closes the master claim?
5. (T3) Which customer response contract resumes an information request?
6. (Day 5, T4, T5) Who detects overdue assignments and information requests?

## 14. Verification and Handoff

Design aligned with foundation D1, D3, D4, D7 and D9, the shared claim-lifecycle specification, T5 data models (#61), and architecture review feedback.

Cross-module database migration dependencies on the admin schema are removed.

Database uniqueness constraints are documented for implementation.

Requires architecture approval and counterpart confirmation before implementation.

No C# implementation, executable migrations or database tests are introduced by this document.
