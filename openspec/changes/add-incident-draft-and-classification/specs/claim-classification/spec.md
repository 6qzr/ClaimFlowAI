# Spec Delta

## Purpose

Defines how the AI proposes claim components for one incident, how weak suggestions are handled, and how the customer's confirmed choice becomes the component list that documents and routing are built from.

## ADDED Requirements

### Requirement: Component suggestions with reasons
The AI service SHALL propose one or more components from the configured categories (Own vehicle damage, Third-party damage, Windscreen, Fire, Theft, Flood, Roadside assistance, Other / uncertain), each with a confidence, a reason citing the customer's facts, and any uncertainties. Suggestions SHALL never be stored as confirmed by the AI. (Assignment 3: Classification; Assignment 1: Classify)

#### Scenario: Two components
- **WHEN** the facts say another car hit the customer's parked car and cracked the windscreen
- **THEN** Own vehicle damage, Third-party damage and Windscreen are suggested, each with its reason

#### Scenario: Classification unavailable
- **WHEN** the AI service fails or times out during classification
- **THEN** the customer can pick components from the full category list, and the saved facts are unchanged

### Requirement: Low confidence becomes Other / uncertain
A suggestion with confidence below the `classification.min_confidence` setting SHALL not be offered. When no suggestion reaches the threshold, the customer SHALL be offered Other / uncertain, which goes to human review. (Assignment 3: Classification; BR-INC-08; BR-COV-03)

#### Scenario: Unclear incident
- **WHEN** the only suggestion is Flood with confidence 0.4
- **THEN** Flood is not offered and Other / uncertain is offered with the reason "unclear incident"

### Requirement: Customer confirms, API validates
Only the customer SHALL confirm, add or remove components, and the API SHALL accept only active categories configured by T5. One incident SHALL keep each category at most once, so overlapping damage is never counted twice. (Assignment 3: Classification; BR-INC-04)

#### Scenario: Customer corrects a suggestion
- **WHEN** the customer removes Third-party damage and keeps Own vehicle damage and Windscreen
- **THEN** exactly those two components are confirmed, with source customer

#### Scenario: Unknown category
- **WHEN** a request confirms the category `engine_failure`, which is not configured
- **THEN** it fails with `invalid_category` and nothing changes

#### Scenario: Another customer's draft
- **WHEN** a customer confirms components on a draft outside their session scope
- **THEN** the system responds as if the draft does not exist

#### Scenario: AI service tries to confirm
- **WHEN** the AI service identity requests a component confirmation
- **THEN** the request is denied, as the access-roles spec requires

### Requirement: Possible coverage issue flag
When a confirmed component is not covered by the product of the applicable policy version, the system SHALL flag it "possible coverage issue" and SHALL still let the customer continue. It SHALL never tell the customer the component is covered or not covered as a decision. (Assignment 3: Classification; BR-COV-02; BR-COV-06)

#### Scenario: Theft on a Basic policy
- **WHEN** the customer confirms Theft and the policy version is Basic
- **THEN** Theft is flagged "possible coverage issue" for the supervisor and the customer can continue
