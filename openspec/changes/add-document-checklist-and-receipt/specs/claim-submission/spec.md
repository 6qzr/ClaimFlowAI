# Spec Delta

## Purpose

Defines how a customer submits a claim from Documents pending: the completeness check, the supervisor-review exception, the durable reference, the acknowledgement and the claim-received event.

## ADDED Requirements

### Requirement: Completeness check at submission
The system SHALL submit a claim only when every mandatory checklist item has its minimum number of current files and none is in needs replacement, or when the customer explicitly asks for a supervisor-review exception with a reason. Otherwise it SHALL fail with `documents_incomplete` listing the items. (Assignment 4: Submission; BR-DOC-04)

#### Scenario: Missing police report
- **WHEN** a customer submits a Theft claim without a police report and without an exception
- **THEN** the request fails with `documents_incomplete` naming the police report, and the claim stays in Documents pending

#### Scenario: Exception in Arabic
- **WHEN** the customer asks for an exception with the reason "تقرير الشرطة لم يصدر بعد"
- **THEN** the claim is submitted, the reason is stored as written, and the claim is flagged for supervisor review of missing documents

#### Scenario: Verification pending does not block
- **WHEN** every mandatory document is present and one is manual verification pending
- **THEN** the claim is submitted and the pending document is shown to the supervisor

#### Scenario: Submission of another customer's claim
- **WHEN** a customer submits a claim outside their session scope
- **THEN** the system responds as if the claim does not exist and nothing changes

### Requirement: Durable reference and acknowledgement
On submission the system SHALL issue a unique reference in the format `AMN-YYYY-NNNNNN`, move the claim from Documents pending to Received through the shared transition policy, and acknowledge "claim received", never "approved". A retried submission SHALL return the same reference. (Assignment 4: Submission; BR-WF-01; QA: Complete submission)

#### Scenario: First submission
- **WHEN** a complete claim is submitted on 20 Dec 2026
- **THEN** the claim is Received with a reference such as `AMN-2026-000123`, and the acknowledgement says the claim was received and is not yet approved

#### Scenario: Retried submit
- **WHEN** the same submission is sent twice, with or without the same idempotency key
- **THEN** both responses carry the same reference and the claim has one Received transition

### Requirement: Claim-received event
In the same transaction as the Received transition, the system SHALL record a `claim.received` event in the shared envelope with the claim ID, reference, reporter ID and exception flag, so T4 can queue the claim and T5 can acknowledge it. (Assignment 4: Submission; QA: Complete submission; QA: Duplicate event)

#### Scenario: Event published once
- **WHEN** a claim is submitted and the outbox dispatcher retries after a timeout
- **THEN** consumers receive the same event ID and process it once

#### Scenario: Notification service down
- **WHEN** the event cannot be delivered because n8n is unavailable
- **THEN** the claim stays Received, the event stays in the outbox, and delivery is retried
