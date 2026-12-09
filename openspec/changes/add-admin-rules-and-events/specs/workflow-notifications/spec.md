# Spec Delta

## Purpose

Defines how claim events become messages in the customer's simulated inbox, and how delivery is logged and retried.

## ADDED Requirements

### Requirement: Customer notified of claim events
The system SHALL create a notification for the customer when the claim is received, documents are requested, the status changes and the claim is closed, in a simulated in-app inbox. No real SMS or email SHALL be sent. A notification SHALL NOT state an approval. (Assignment 5: Management and administration; BR-NOT-01; QA: Complete submission)

#### Scenario: Claim received
- **WHEN** the event `claim.received` arrives for claim AMN-2026-000123
- **THEN** the customer's inbox shows "Claim received" with the claim reference

### Requirement: Once per recipient
The system SHALL create at most one notification for each event and recipient, and a repeated event SHALL return the existing notification. (Assignment 5: Management and administration; BR-NOT-02; QA: Duplicate event)

#### Scenario: Same event twice
- **WHEN** the same event arrives twice
- **THEN** the recipient has exactly one notification

### Requirement: Delivery log and retries
The system SHALL record each delivery attempt and, after a failure, retry up to 3 times with backoff before marking the notification failed. A failed delivery SHALL NOT change the claim. (Assignment 5: Management and administration; BR-NOT-02; QA: AI or registry unavailable)

#### Scenario: Every attempt fails
- **WHEN** delivery fails on the first try and on all 3 retries
- **THEN** the notification is marked failed, four attempts are logged and the claim is unchanged

#### Scenario: Automation down
- **WHEN** n8n is unavailable while a claim is received
- **THEN** the claim is saved, the event waits in the outbox and is delivered when n8n returns

### Requirement: Own inbox only (customer role)
The system SHALL show a customer only their own notifications. (Assignment 5: Management and administration; QA: Unauthorized access)

#### Scenario: Another customer's notification
- **WHEN** a customer asks for a notification that belongs to another customer
- **THEN** the system answers as if it does not exist
