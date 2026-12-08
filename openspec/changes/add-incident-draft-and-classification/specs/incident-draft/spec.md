# Spec Delta

## Purpose

Defines the incident draft a verified customer builds in the chat: how it is saved, resumed and expired, how facts are shown and corrected, how the incident date selects the policy version, and when the draft hands over to documents.

## ADDED Requirements

### Requirement: Draft saved after every interaction
The system SHALL create a draft (a claim in state Draft) when a verified customer starts reporting an incident for a vehicle and policy in their session scope, and SHALL save it after every customer message, fact edit or component choice. (Assignment 3: Collect and confirm facts; BR-INC-01)

#### Scenario: Message saved
- **WHEN** a customer sends "سيارة صدمت سيارتي وهي واقفة at City Centre Muscat"
- **THEN** the message, exactly as written, and any facts drawn from it are stored before the reply is shown

#### Scenario: Draft of another customer
- **WHEN** a customer requests a draft outside their session scope
- **THEN** the system responds as if the draft does not exist

### Requirement: Resume and expiry
A verified customer SHALL be able to resume their open draft with all messages, facts and components. A draft with no activity for 30 days SHALL be deleted with its messages and its Draft claim. (Assignment 3: Collect and confirm facts; BR-INC-01; QA: English/Arabic, draft resume, corrections, multi-component)

#### Scenario: Resume next day
- **WHEN** a customer verifies again the day after leaving a draft
- **THEN** the chat offers to resume it and shows the facts already given

#### Scenario: Expired draft
- **WHEN** a draft has had no activity for 30 days
- **THEN** it is deleted and no longer offered for resume

### Requirement: Editable incident summary
The system SHALL show a summary of incident facts in which each fact is unknown, extracted or confirmed, and SHALL let the customer correct or confirm any fact while the claim is in Draft. A fact the customer has not given SHALL stay unknown. Once the claim leaves Draft, facts and components SHALL be read-only for the customer. (Assignment 3: Collect and confirm facts; BR-INC-03; BR-INC-07)

#### Scenario: Correction
- **WHEN** the customer changes the location from "Ruwi" to "الخوير" in the summary
- **THEN** the fact is stored as written, confirmed, with source customer

#### Scenario: Locked after leaving the draft
- **WHEN** a customer tries to change a fact of a claim in Documents pending
- **THEN** the request fails with `draft_locked` and the fact is unchanged

### Requirement: Incident date confirmation and policy context
The system SHALL resolve relative dates against the session date in Asia/Muscat, ask the customer to confirm the result, and then use the policy version effective on that date from T1's lookup. If the confirmed date changes, the policy version SHALL be looked up again. If no version covers the date, the draft SHALL be flagged and may continue. (Assignment 3: Collect and confirm facts; BR-INC-02; BR-POL-02; BR-POL-03; QA: Multiple vehicles and historical policy)

#### Scenario: Relative date
- **WHEN** on Mon 7 Dec 2026 the customer writes "yesterday evening" and confirms
- **THEN** the incident date is Sun 6 Dec 2026 and the policy version effective that day is used

#### Scenario: No policy on the date
- **WHEN** the confirmed date is outside every policy version
- **THEN** the draft is flagged "no active policy on incident date" and the customer can continue

#### Scenario: Policy lookup unavailable
- **WHEN** T1's policy lookup times out after the date is confirmed
- **THEN** the date stays confirmed, the policy context is marked pending, and nothing is lost

### Requirement: Possible duplicate alert
When the incident date is confirmed, the system SHALL check for an open draft or claim for the same vehicle with an incident date within ±2 days, and SHALL show an alert while letting the customer continue. (Assignment 3: Collect and confirm facts; BR-INC-05)

#### Scenario: Earlier claim two days before
- **WHEN** the vehicle has a received claim dated 5 Dec and the customer confirms 6 Dec
- **THEN** the chat shows a possible-duplicate alert and the customer may continue

### Requirement: Manual form when AI is unavailable
The system SHALL offer a manual form with the same facts whenever the AI service fails or times out, and SHALL keep everything already saved. (Assignment 3: Collect and confirm facts; QA: LLM/registry outage, prompt injection, unauthorized access)

#### Scenario: AI service down
- **WHEN** the AI service does not answer within 30 seconds
- **THEN** the customer's message is saved and the chat offers the manual form

### Requirement: Leaving the draft
The system SHALL move the claim from Draft to Documents pending only when the incident date is confirmed, a location and a description are given, and at least one component is confirmed, and SHALL then create one claim component per confirmed component. (Assignment 3: Classification; BR-INC-06; BR-INC-04)

#### Scenario: Missing location
- **WHEN** the customer confirms with no location
- **THEN** the request fails with `incident_incomplete` naming `location`, and the claim stays in Draft

#### Scenario: Complete draft
- **WHEN** a complete draft with Own vehicle damage and Windscreen confirmed is submitted to documents
- **THEN** the claim is in Documents pending with two components in Pending routing
