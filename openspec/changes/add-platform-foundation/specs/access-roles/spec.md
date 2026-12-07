# Spec Delta

## Purpose

Defines who can do what in ClaimFlow AI: the roles, the data each role may see, and how the API enforces those limits for people and for the AI service.

## ADDED Requirements

### Requirement: Role set
Every session SHALL carry exactly one role: customer-full, customer-policy-only, supervisor, senior-supervisor, department-officer (bound to one department), administrator, management-viewer, or the ai-service identity. (Assignment 5; BR-ROLE)

#### Scenario: Officer bound to a department
- **WHEN** a department officer of Vehicle assessment signs in
- **THEN** their session states the role department-officer and the department Vehicle assessment

### Requirement: Server-side enforcement
The API SHALL check the caller's role and data scope on every request, whatever the UI shows. A request outside the caller's scope SHALL return "not found" without revealing whether the record exists. (Assignment 2: Verification; QA: Unauthorized access)

#### Scenario: Hidden button bypassed
- **WHEN** a customer calls the supervisor-forward endpoint directly
- **THEN** the request is denied and nothing changes

#### Scenario: Guessing another claim
- **WHEN** a customer requests a claim ID that belongs to someone else
- **THEN** the response is "not found", the same as for an ID that does not exist

### Requirement: Customer data scope
A customer-full session SHALL reach only that customer's permitted vehicles, policies and claims. A customer-policy-only session SHALL reach only its one policy and that policy's claims. (Assignment 2: Option A and B; BR-ID-01, BR-ID-02)

#### Scenario: Policy-only access
- **WHEN** a customer verified by policy number requests their profile or another vehicle
- **THEN** the request is denied and no other personal details are returned

### Requirement: Personnel data scope
Supervisors SHALL see the claims in their own queue. Senior supervisors SHALL see all queues. Department officers SHALL see only components routed to their department. Management viewers SHALL have read-only access to aggregated reports. (Assignment 5; BR-ROLE)

#### Scenario: Officer opens another department's component
- **WHEN** a Roadside service officer requests a component routed to Special investigation
- **THEN** the response is "not found"

### Requirement: Administrators do not decide claims
Administrators SHALL manage configuration, users and departments, but SHALL NOT perform any claim or component transition. (Assignment 5: Management and administration)

#### Scenario: Administrator tries to approve
- **WHEN** an administrator requests to approve a component
- **THEN** the request is denied

### Requirement: Read-only AI service identity
The AI service SHALL call the API with its own service credential, limited to the read endpoints its tools need and to writing AI results. It SHALL have no other write access to business data. (Assignment 6: do not let Python modify C# tables; read-only MCP tools)

#### Scenario: AI service tries to change a claim
- **WHEN** the AI service credential calls a claim-update endpoint
- **THEN** the request is denied and logged with its correlation ID

#### Scenario: Copilot reads within the officer's scope
- **WHEN** the copilot looks up a claim for a supervisor
- **THEN** it returns only data that supervisor is allowed to see

### Requirement: Separate entry points for customers and staff
The web app's landing page SHALL be the customer chat, where identification and OTP verification happen as chat steps. Staff SHALL sign in on a separate staff login page that is not part of the customer chat, and each staff role SHALL land on its own dashboard: supervisor, department officer, administrator or management viewer. (Trainer requirement, 7 Dec; Assignment 5)

#### Scenario: Visitor opens the app
- **WHEN** a visitor opens the web app's root address
- **THEN** the chat starts and asks them to identify with mobile number and licence, or with a policy number

#### Scenario: Officer signs in
- **WHEN** a department officer signs in on the staff login page
- **THEN** they land on the department officer dashboard for their department

#### Scenario: Customer opens a staff address
- **WHEN** a customer session opens a staff dashboard address
- **THEN** the staff login page is shown and no staff data is returned

#### Scenario: API does not answer
- **WHEN** the customer sends a chat message and the API does not answer
- **THEN** the message is marked as not sent and the typed text is kept for resending

#### Scenario: Arabic or mixed text
- **WHEN** the customer types Arabic or mixed Arabic and English text in the chat
- **THEN** the text is accepted and shown as typed
