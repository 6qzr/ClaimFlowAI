# Spec Delta

## Purpose

Defines the dashboard numbers for managers and the AI summary that describes them.

## ADDED Requirements

### Requirement: Deterministic metrics
The system SHALL calculate volume, outstanding claims, aging and workload in C# when asked, excluding drafts, and the same data SHALL give the same numbers. (Assignment 5: Management and administration; BR-ROLE)

#### Scenario: Repeated request
- **WHEN** a management viewer opens the metrics twice and the data has not changed
- **THEN** the numbers are identical

#### Scenario: Filter by department
- **WHEN** the viewer filters outstanding claims by department
- **THEN** only components assigned to that department, as T4 reports them, are counted

### Requirement: Management viewer only
The system SHALL let only a management viewer read metrics, and SHALL NOT let the viewer change any record. (Assignment 5: Management and administration; BR-ROLE; QA: Unauthorized access)

#### Scenario: Administrator or customer asks for metrics
- **WHEN** an administrator or a customer requests a metrics endpoint
- **THEN** the request is denied and no numbers are returned

### Requirement: Summary never adds numbers
The system SHALL ask the AI service to describe only the computed metrics, SHALL reject a summary that contains a number not in its input, and SHALL show the numbers when the AI service is unavailable. (Assignment 5: Management and administration; Project context: AI authority; QA: AI or registry unavailable)

#### Scenario: Invented number
- **WHEN** the AI summary contains a count that is not in the metrics sent to it
- **THEN** the summary is rejected and the run is stored as `ai_unavailable`

#### Scenario: AI service down
- **WHEN** the AI service cannot be reached
- **THEN** the dashboard still shows all metrics and the summary says it is unavailable
