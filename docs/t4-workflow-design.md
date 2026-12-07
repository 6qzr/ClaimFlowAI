
# T4 - Personnel Workflow Design

## 1. Overview

- Project: ClaimFlow AI
- Owner: T4
- Issue: #11
- Sprint: 1
- Week: 1
- Day: 2
- Date: 7 December 2026
- Status: Proposed

This document defines the database design, state
transitions, role permissions and audit trail for
the personnel workflow module.

The module allows supervisors and department
officers to review, route and process received
insurance claims.

## 2. Scope

### In Scope

- Supervisor claim assignment.
- Department component assignment.
- Claim and component state transitions.
- Human approval and rejection.
- Additional information requests.
- Reassignment and escalation.
- Workflow audit trail.
- Integration with T3 and T5.

### Out of Scope

- Customer identity verification.
- Incident classification.
- Document analysis.
- Notification delivery.
- AI copilot implementation.
- Automatic AI approval or rejection.

## 3. Database Design

### 3.1 ClaimAssignments

Stores supervisor and department assignments.

| Column | Type | Constraint |
|---|---|---|
| Id | UUID | PK |
| ClaimId | UUID | FK, Required |
| ComponentId | UUID | FK, Nullable |
| AssignedUserId | UUID | FK, Nullable |
| DepartmentId | UUID | FK, Nullable |
| AssignmentType | String | Required |
| Status | String | Required |
| AssignedAt | Timestamp | Required |
| CompletedAt | Timestamp | Nullable |

Assignment types:

- Supervisor
- Department

Assignment statuses:

- Pending
- Assigned
- InProgress
- AwaitingInformation
- Completed
- Cancelled

Supervisor assignments are claim-level assignments.

Department assignments are component-level
assignments and require a department.

Only one active assignment of the same type
is permitted for the relevant claim or component.

### 3.2 WorkflowActions

Stores an append-only audit history of workflow
actions.

| Column | Type | Constraint |
|---|---|---|
| Id | UUID | PK |
| ClaimId | UUID | FK, Required |
| AssignmentId | UUID | FK, Nullable |
| ComponentId | UUID | FK, Nullable |
| ActorId | UUID | FK, Nullable |
| ActorType | String | Required |
| Action | String | Required |
| PreviousStatus | String | Nullable |
| NewStatus | String | Nullable |
| Reason | String | Nullable |
| CorrelationId | String | Required |
| IdempotencyKey | String | Required |
| CreatedAt | Timestamp | Required |

Supported actions:

- Assign
- StartReview
- Forward
- Return
- RequestInformation
- Resubmit
- RecordFinding
- Approve
- Reject
- Reassign
- Escalate
- Close

ActorType distinguishes human actions from
system-generated assignment or escalation actions.

Audit records must not be modified or deleted
through normal application endpoints.

### 3.3 ComponentDecisions

Stores human decisions for claim components.

| Column | Type | Constraint |
|---|---|---|
| Id | UUID | PK |
| ComponentId | UUID | FK, Required |
| AssignmentId | UUID | FK, Required |
| DecidedBy | UUID | FK, Required |
| Decision | String | Required |
| Reason | String | Required |
| DecidedAt | Timestamp | Required |

Decision values:

- Approved
- Rejected

The decision must be performed by an authorized
human reviewer.

The AI copilot cannot create component decisions.

### 3.4 InformationRequests

Stores requests for additional customer information.

| Column | Type | Constraint |
|---|---|---|
| Id | UUID | PK |
| AssignmentId | UUID | FK, Required |
| RequestedBy | UUID | FK, Required |
| Description | String | Required |
| PreviousStatus | String | Required |
| Status | String | Required |
| RequestedAt | Timestamp | Required |
| DueAt | Timestamp | Required |
| RespondedAt | Timestamp | Nullable |

Request statuses:

- Pending
- Responded
- Expired

The previous review stage is retained so that
the work can return to the correct reviewer.

## 4. Data Ownership

| Entity | Owner | Service | Schema | Migration |
|---|---|---|---|---|
| Claims | T3 / Shared | .NET | Business | EF Core |
| ClaimComponents | T2 / Shared | .NET | Business | EF Core |
| Users | T5 / Shared | .NET | Business | EF Core |
| Roles | T5 / Shared | .NET | Business | EF Core |
| Departments | T5 | .NET | Business | EF Core |
| ClaimAssignments | T4 | .NET | Business | EF Core |
| WorkflowActions | T4 | .NET | Business | EF Core |
| ComponentDecisions | T4 | .NET | Business | EF Core |
| InformationRequests | T4 | .NET | Business | EF Core |
| WorkflowEvents | T5 | .NET | Business | EF Core |

Shared entity names and identifier types must
be confirmed with their owners.

T4 does not duplicate tables owned by other modules.

Python accesses business records only through
documented and authorized .NET APIs.

## 5. Entity Relationship Diagram

```mermaid
erDiagram
    CLAIMS ||--o{ CLAIM_COMPONENTS : contains
    CLAIMS ||--o{ CLAIM_ASSIGNMENTS : has
    CLAIMS ||--o{ WORKFLOW_ACTIONS : tracks

    CLAIM_COMPONENTS o|--o{ CLAIM_ASSIGNMENTS : routed
    CLAIM_COMPONENTS ||--o{ COMPONENT_DECISIONS : receives
    CLAIM_COMPONENTS o|--o{ WORKFLOW_ACTIONS : tracks

    USERS o|--o{ CLAIM_ASSIGNMENTS : handles
    USERS o|--o{ WORKFLOW_ACTIONS : performs
    USERS ||--o{ COMPONENT_DECISIONS : decides
    USERS ||--o{ INFORMATION_REQUESTS : requests

    DEPARTMENTS o|--o{ CLAIM_ASSIGNMENTS : receives

    CLAIM_ASSIGNMENTS o|--o{ WORKFLOW_ACTIONS : records
    CLAIM_ASSIGNMENTS ||--o{ COMPONENT_DECISIONS : records
    CLAIM_ASSIGNMENTS ||--o{ INFORMATION_REQUESTS : requires
```

## 6. Claim Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Received
    Received --> SupervisorReview: StartReview
    SupervisorReview --> DepartmentalProcessing: Forward
    SupervisorReview --> AwaitingInformation: Return
    DepartmentalProcessing --> AwaitingInformation: RequestInformation
    AwaitingInformation --> SupervisorReview: ResumeSupervisorReview
    AwaitingInformation --> DepartmentalProcessing: ResumeDepartmentReview
    DepartmentalProcessing --> Resolved: AllComponentsResolved
    Resolved --> Closed: Close
    Closed --> [*]
```

### Claim Transition Rules

| Current State | Action | Next State | Actor |
|---|---|---|---|
| Received | StartReview | SupervisorReview | Supervisor |
| SupervisorReview | Forward | DepartmentalProcessing | Supervisor |
| SupervisorReview | Return | AwaitingInformation | Supervisor |
| DepartmentalProcessing | RequestInformation | AwaitingInformation | Department Officer |
| AwaitingInformation | Resume | Previous Review Stage | Authorized Workflow |
| DepartmentalProcessing | Resolve | Resolved | System |
| Resolved | Close | Closed | Authorized Staff |

The master claim becomes Resolved only when
all components are resolved.

Component-level progress must remain independent.

Partial routing and mixed component states require
an agreed master-status aggregation rule.

Reassignment and escalation do not automatically
change the master claim status.

Closed claims cannot be modified through normal
workflow operations.

## 7. Component Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Assigned: Forward
    Assigned --> UnderReview: StartReview
    UnderReview --> AwaitingInformation: RequestInformation
    AwaitingInformation --> UnderReview: Resume
    UnderReview --> Approved: HumanApproval
    UnderReview --> Rejected: HumanRejection
    Approved --> Closed
    Rejected --> Closed
    Closed --> [*]
```

Each component is processed independently.

Approval and rejection outcomes remain stored
even after a component is closed.

Direct rejection by a department officer is
subject to product-owner confirmation.

## 8. Role Permissions

| Role | Permissions |
|---|---|
| Supervisor | Review assigned claims, forward, return, reassign and escalate |
| Senior Supervisor | Supervisor permissions across all queues and escalations |
| Department Officer | Review assigned department components, record findings, request information and make permitted decisions |
| Administrator | Manage configuration, users and departments; no claim decisions |
| Management Viewer | Read-only dashboards and reports |
| Customer | Track permitted claims and respond to information requests |
| AI Copilot | Read-only access to authorized claim and policy information |

Authorization must be enforced by the backend.

The actor identity must be obtained from the
authenticated session, not the request body.

Unauthorized actions must not change any
business records.

## 9. Department Routing

Based on BR-WF-03.

| Component | Department |
|---|---|
| Own Vehicle Damage | Vehicle Assessment |
| Windscreen | Vehicle Assessment |
| Fire | Vehicle Assessment |
| Flood | Vehicle Assessment |
| Third-party Damage | Third-party Review |
| Theft | Special Investigation |
| Roadside Assistance | Roadside Service |
| Other / Uncertain | General Review |

Suspicious or inconsistent evidence requires
Special Investigation.

Pending policy verification requires General Review.

Routing rules are configured by T5.

The supervisor authorizes each forwarding action.

Conflicting routing priorities must be confirmed
with the product owner.

## 10. Business Rules

The following rules are ASSUMED v0.1 and are
pending product-owner confirmation.

- BR-WF-01: Claim submission is idempotent.
- BR-WF-02: Assign to the supervisor with the
  fewest open claims. Break ties using the
  longest time since the last assignment.
- BR-WF-03: Route components according to
  configured department rules.
- BR-WF-04: Escalate claims unassigned for more
  than one working day or in supervisor review
  for more than two working days.
- BR-WF-05: Wait for additional information for
  up to 14 days, with a reminder on day seven.
  After expiry, return the work to the reviewer
  with a flag.
- BR-WF-06: Resolve the master claim only when
  every component is resolved.
- BR-ROLE: Enforce role and assignment permissions.
- BR-NOT-01: Notify customers of document requests,
  status changes and closure.
- BR-NOT-02: Prevent duplicate event delivery.
- BR-COV-03: Uncertain coverage requires human review.
- BR-COV-06: Uncovered or uncertain components
  can still be submitted for human review.
- BR-POL-03: Missing applicable policy versions
  must be flagged for human review.
- BR-ID-05: Registry discrepancies and pending
  verification do not automatically reject claims.

Working days are Sunday to Thursday.

## 11. Audit Trail

Every successful workflow action records:

- Claim and component identifiers.
- Assignment identifier, when applicable.
- Actor identity and actor type.
- Action performed.
- Previous and new statuses.
- Reason, when applicable.
- UTC timestamp.
- Correlation ID.
- Idempotency key.

State changes and audit records must be committed
in the same database transaction.

Concurrent requests must not create duplicate
active assignments or conflicting decisions.

Failed authorization and invalid transitions
must not modify business state.

Security failures are recorded separately from
successful business workflow actions.

## 12. Integration Contracts

The following contracts and paths are proposed
for agreement with T2, T3 and T5 by Day 5.

| Contract | Owner | Consumer |
|---|---|---|
| Claim Received Event | T3 | T4 |
| Personnel Queue API | T4 | Personnel UI |
| Claim Review API | T4 | Personnel UI |
| Workflow Transition API | T4 | Personnel UI |
| Customer Claim Status API | T4 | Customer UI |
| Routing Configuration API | T5 | T4 |
| Workflow Status Event | T4 | T5 |

Proposed contract locations:

- contracts/personnel-workflow.openapi.yaml
- contracts/events/workflow-status-changed.schema.json

T3 and T5 must confirm their consumed and
published contract locations.

Mock claims, routing rules and event receivers
will be used until the real modules are ready.

### T3 - Claim Intake

T3 provides the received claim identifier,
reference, confirmed components and authorized
evidence references.

T4 creates the supervisor assignment
idempotently.

### T5 - Configuration and Events

T5 provides routing configuration and receives
workflow status events.

Workflow events must be durably recorded with
the workflow transaction using an agreed
outbox or event persistence contract.

T5 handles notification delivery and retries.

## 13. Sample Input and Output

### Sample Input

A supervisor forwards a vehicle damage component.

```json
{
  "claimId": "11111111-1111-4111-8111-111111111111",
  "componentId": "22222222-2222-4222-8222-222222222222",
  "action": "Forward",
  "reason": "Documents reviewed and ready for assessment.",
  "idempotencyKey": "forward-demo-001"
}
```

### Expected Output

```json
{
  "claimReference": "AMN-2026-000123",
  "claimStatus": "DepartmentalProcessing",
  "componentStatus": "Assigned",
  "department": "Vehicle Assessment",
  "assignmentId": "33333333-3333-4333-8333-333333333333",
  "auditId": "44444444-4444-4444-8444-444444444444",
  "eventType": "WorkflowStatusChanged",
  "status": "Success"
}
```

All sample data is synthetic.

## 14. Acceptance Criteria

### Scenario 1: Supervisor Assignment

- Given a newly received claim
- When the claim enters the personnel workflow
- Then it is assigned according to BR-WF-02.

### Scenario 2: Department Routing

- Given a confirmed claim component
- When an authorized supervisor forwards it
- Then a department assignment is created
  according to BR-WF-03.

### Scenario 3: Audit Trail

- Given a valid workflow action
- When the action succeeds
- Then its actor, previous status, new status,
  reason and timestamp are recorded.

### Scenario 4: Unauthorized Action

- Given a user without the required permission
- When the user requests a workflow transition
- Then access is denied and no state is changed.

### Scenario 5: Invalid Transition

- Given a closed claim
- When a user attempts to forward the claim
- Then the transition is rejected.

### Scenario 6: Multiple Components

- Given a claim with two components
- When only one component is resolved
- Then the master claim is not resolved.

### Scenario 7: Duplicate Request

- Given a previously processed workflow request
- When the request is retried with the same key
- Then no duplicate assignment, decision or
  event is created.

### Scenario 8: Additional Information

- Given a claim awaiting information
- When the information request expires
- Then it returns to its previous reviewer
  with an expiry flag.

### Scenario 9: AI Unavailable

- Given that the AI service is unavailable
- When an authorized employee reviews a claim
- Then manual review remains available and
  existing claim records are preserved.

## 15. Open Questions

The following decisions require confirmation:

1. Can department officers reject components
   directly or only recommend rejection?

2. How should the master claim status represent
   components in different review stages?

3. Which routing rule takes priority when
   multiple exception flags apply?

4. Which staff role closes the master claim?

5. Are the shared table names and UUID identifiers
   consistent with the team database design?

6. How will T4 and T5 share durable event
   persistence and idempotency?

7. What customer response contract will resume
   an information request?

## 16. Verification and Handoff

- Review against Assignment Section 5.
- Review against Assignment Sections 6 and 9.
- Review against assumed business rules.
- Confirm shared entities with T2, T3 and T5.
- Review ERD and state transition diagrams.
- Send design notes to T2 for OpenSpec preparation.
- Obtain architecture and counterpart approval.

No implementation or migration is included in
this proposed Day 2 design document.

Implementation will follow the approved
OpenSpec change.
