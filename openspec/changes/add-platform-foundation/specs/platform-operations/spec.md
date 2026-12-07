# Spec Delta

## Purpose

Sets the shared operational conventions (tracing, errors, idempotency, resilience, health and logging) that every ClaimFlow AI service and module follows, so modules integrate predictably and failures never lose data.

## ADDED Requirements

### Requirement: Correlation ID on every request
Every inbound request SHALL carry an `X-Correlation-ID`. A new one is generated when it is missing. The ID SHALL be returned in the response, passed on every downstream call and event, and written in every log line. (Assignment 6: Architecture boundaries)

#### Scenario: Missing header
- **WHEN** a request without `X-Correlation-ID` reaches the API
- **THEN** the API generates one, returns it in the response header and passes it to the AI service call it makes

### Requirement: Structured errors
Every error response SHALL use one JSON format with a stable `code`, a human-readable `title`, the HTTP `status`, the `correlationId` and optional field `errors`. It SHALL never expose stack traces or internal details. (Assignment 6: Architecture boundaries)

#### Scenario: Validation failure
- **WHEN** a request is missing a required field
- **THEN** the response is 400 with code `validation_failed` and the field named under `errors`

#### Scenario: Unexpected failure
- **WHEN** an unhandled exception occurs
- **THEN** the response is 500 with code `internal_error` and the correlation ID, and no stack trace

### Requirement: Idempotent requests and events
Requests that create records or trigger side effects SHALL accept an `Idempotency-Key`. A repeat with the same key within 24 hours SHALL return the original result without repeating the side effect. Event consumers SHALL ignore an event ID they have already processed. (QA: Duplicate event)

#### Scenario: Retried submission
- **WHEN** a client sends the same submission twice with one `Idempotency-Key`
- **THEN** both responses carry the same claim reference and only one claim-received event exists

#### Scenario: Duplicate webhook
- **WHEN** n8n receives the same event ID twice
- **THEN** the second delivery causes no notification and no state change

### Requirement: Bounded timeouts and retries
Every outbound call SHALL have a timeout, and SHALL be retried at most 3 times with backoff, only for timeouts and server errors. A request that fails validation SHALL never be retried. (Assignment 6: Architecture boundaries)

#### Scenario: Registry keeps timing out
- **WHEN** a registry call times out on all retries
- **THEN** the caller stops retrying and records verification as pending, keeping the customer's progress

### Requirement: Work survives AI outages
Drafts, uploads and claims SHALL be saved by the API before any AI call. An AI failure SHALL lead to a manual or pending path, and SHALL never lose customer input or block submission. (Assignment 6; QA: AI or registry unavailable)

#### Scenario: AI service down during incident reporting
- **WHEN** the AI service is unreachable while a customer describes an incident
- **THEN** their text is saved to the draft and the manual incident form is offered

#### Scenario: AI service down during document analysis
- **WHEN** document analysis fails
- **THEN** the upload is kept and the document is marked manual verification pending

### Requirement: Health checks
Each service SHALL expose a liveness check (the process is running) and a readiness check (it can serve requests, with the status of each dependency). The Compose setup SHALL use these checks to start services in the right order. (Assignment 6: Delivery)

#### Scenario: Database unreachable
- **WHEN** the API cannot reach PostgreSQL
- **THEN** liveness reports healthy, readiness reports unhealthy, and readiness names the database

### Requirement: No secrets or sensitive values in logs or source
Secrets SHALL come only from environment configuration and SHALL never be committed. Logs SHALL never contain API keys, tokens or OTP codes, and SHALL mask licence and policy numbers. (Assignment 6: keep secrets out of Git)

#### Scenario: OTP verification is logged
- **WHEN** a customer submits an OTP
- **THEN** the log records the attempt and its outcome, without the code itself
