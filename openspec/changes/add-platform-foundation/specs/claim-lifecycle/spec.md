# Spec Delta

## Purpose

Defines the states a claim and each of its components move through, which transitions are allowed, and the audit trail every module records, so all five modules share one claim lifecycle.

## ADDED Requirements

### Requirement: Master claim states
The system SHALL keep every claim in exactly one master state: Draft, Documents pending, Received, Supervisor review, Departmental processing, Awaiting information, Resolved or Closed. (Assignment 5: Lifecycle)

#### Scenario: New draft
- **WHEN** a verified customer starts reporting an incident
- **THEN** a claim is created in state Draft

#### Scenario: Submission
- **WHEN** the customer confirms a claim in Documents pending
- **THEN** the claim moves to Received and keeps no other state

### Requirement: Allowed transitions only
The system SHALL accept only these transitions: Draft→Documents pending→Received→Supervisor review→Departmental processing→Resolved→Closed; Supervisor review or Departmental processing→Awaiting information; Awaiting information→the state it came from. It SHALL reject any other transition with error code `invalid_transition`. (Assignment 5: Lifecycle)

#### Scenario: Skipping states is rejected
- **WHEN** any caller requests Draft→Closed
- **THEN** the request fails with `invalid_transition` and the claim state is unchanged

#### Scenario: Return from awaiting information
- **WHEN** the customer answers a request while the claim is in Awaiting information, having come from Supervisor review
- **THEN** the claim returns to Supervisor review

### Requirement: Component status
Each confirmed claim component SHALL have its own status (Pending routing, In department, Awaiting information, Approved, Rejected or Closed), and the master claim SHALL become Resolved only when every component is Approved, Rejected or Closed. (Assignment 5: Department workflow; BR-WF-06)

#### Scenario: One component still open
- **WHEN** a claim has two components, one Closed and one In department
- **THEN** the master claim stays in Departmental processing

#### Scenario: Last component closed
- **WHEN** the last open component of a claim is closed by a department officer
- **THEN** the master claim moves to Resolved

### Requirement: Append-only audit trail
Every claim or component transition SHALL record an audit entry with actor, actor role, timestamp, previous status, new status, reason and correlation ID. Audit entries SHALL never be edited or deleted. (Assignment 5: Supervisor work queue; QA: Supervisor routes component)

#### Scenario: Supervisor returns a claim
- **WHEN** a supervisor returns a claim for more information, giving the reason "Police report unreadable"
- **THEN** an audit entry records the supervisor, their role, the time, Supervisor review→Awaiting information and that reason

#### Scenario: Attempt to alter history
- **WHEN** any user or service tries to update or delete an audit entry
- **THEN** the request is denied and the entry is unchanged

### Requirement: Customer-visible status only
Customers SHALL see a simplified status and the dates it changed, but never internal audit entries, actor names or internal notes. (Assignment 1: Track; QA: Unauthorized access)

#### Scenario: Customer views their claim
- **WHEN** a verified customer opens their claim in Supervisor review
- **THEN** they see "In review" and its date, without reviewer names or notes

#### Scenario: Customer requests another customer's history
- **WHEN** a customer requests the status history of a claim outside their session scope
- **THEN** the system responds as if the claim does not exist

### Requirement: Decisions are human-only
Only an authenticated human in an authorized role SHALL move a claim or component to Approved, Rejected, Resolved or Closed. The AI service SHALL never perform these transitions. (Assignment: Scope and operating assumptions)

#### Scenario: AI service attempts approval
- **WHEN** the AI service identity requests a component transition to Approved
- **THEN** the request is denied and an audit-security event is logged
