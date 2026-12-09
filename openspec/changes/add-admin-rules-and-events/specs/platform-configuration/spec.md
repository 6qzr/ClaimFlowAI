# Spec Delta

## Purpose

Defines the records, rules and settings an administrator manages, and how other modules read them.

## ADDED Requirements

### Requirement: Administrator-managed configuration
The system SHALL let an administrator create, change and switch off departments, staff users, products and claim categories, and change document rules, routing rules and settings. Switched-off records SHALL NOT be deleted, and a change SHALL apply to the next read. (Assignment 5: Management and administration; BR-ROLE)

#### Scenario: Rule change reaches the next lookup
- **WHEN** an administrator changes the minimum damage photographs of a category from 2 to 3
- **THEN** the next checklist lookup for that category returns 3

#### Scenario: Switched off, not deleted
- **WHEN** an administrator switches off a category used by old claims
- **THEN** the category is no longer offered for new claims and the old claims still show it

#### Scenario: Non-administrator denied
- **WHEN** a customer or a supervisor tries to change a rule
- **THEN** the request is denied and nothing changes

### Requirement: Administrator-only configuration endpoints
The system SHALL allow only an administrator to read or change the configuration endpoints under `/api/admin`: departments, users, products, categories, document rules, routing rules and settings. The notification and metrics endpoints have their own roles. (Assignment 5: Management and administration; BR-ROLE; QA: Unauthorized access)

#### Scenario: Customer reads configuration
- **WHEN** a customer requests the list of staff users
- **THEN** the request is denied and no user is returned

### Requirement: Valid values only
The system SHALL accept only seeded setting keys, and SHALL check each value's type and range before saving. (Assignment 5: Management and administration; BR-WF-04; BR-WF-05; BR-NOT-02)

#### Scenario: Unknown setting
- **WHEN** an administrator sends a setting key that is not seeded
- **THEN** the request fails with not found and no setting is created

#### Scenario: Reminder after the deadline
- **WHEN** an administrator sets the reminder day after the last day of the information request
- **THEN** the request is rejected with a clear message and the setting is unchanged

### Requirement: Routing destinations stay valid
The system SHALL refuse to switch off a department that routing rules still point to. (Assignment 5: Management and administration; BR-WF-03)

#### Scenario: Department still routed
- **WHEN** an administrator switches off a department that has routing rules
- **THEN** the request fails with `in_use` and the department stays active

### Requirement: Rules read by other modules
The system SHALL publish active categories, the combined document rules for chosen categories, and the routing rules for T2, T3 and T4 to read. (Assignment 5: Management and administration; BR-DOC-01; BR-DOC-02; BR-WF-03)

#### Scenario: Combined checklist
- **WHEN** T3 asks for the rules of windscreen and theft
- **THEN** the answer lists each document type once with its minimum and maximum files

#### Scenario: Administration area unavailable
- **WHEN** the configuration store cannot be read
- **THEN** the caller receives a structured error and no claim data is changed
