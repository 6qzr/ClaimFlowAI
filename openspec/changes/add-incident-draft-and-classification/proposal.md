# Proposal

## Why

After identification (T1), the customer must describe what happened in their own words, in English, Arabic or mixed text, and leave with a confirmed list of claim components that T3 can build a document checklist from. Without an agreed draft, fact set and component list, T3 and T4 cannot build against T2 before Day 20. The sprint plan asks for this contract by Day 5.

**Owner:** T2 (incident conversation, claim classification and draft). **Counterparts:** T1 (verified session and policy lookup by incident date), T3 (consumes confirmed components), T4 (reads the draft summary in the supervisor view), T5 (configured component categories and settings).

## What Changes

- A **draft** is created when a verified customer starts reporting, saved after every meaningful interaction, resumable, and deleted after 30 days without activity.
- An **editable incident summary** of structured facts. Each fact is unknown, extracted or confirmed, and keeps its source. Unknown facts stay unknown.
- **Incident date confirmation** resolves relative dates in Asia/Muscat, asks the customer to confirm, and recomputes the applicable policy version through T1.
- **AI extraction and follow-up questions**, with a **manual form** whenever the AI is unavailable.
- **AI classification** proposes components with reasons and uncertainties. Suggestions under a confidence threshold are not offered; the customer gets "Other / uncertain" instead. The customer confirms, and the API validates against T5's configured categories.
- **Duplicate alerts** for the same vehicle within ±2 days. The customer may continue.
- **Leaving the draft** needs a confirmed incident date, a location, a description and at least one confirmed component. The claim then moves to Documents pending, and facts and components lock.

## Capabilities

### New Capabilities
- `incident-draft`: draft lifecycle, editable summary, date confirmation and policy context, duplicate alerts, manual form and hand-off to documents.
- `incident-extraction`: structured fact extraction, follow-up questions, language handling and untrusted input.
- `claim-classification`: component suggestions, the confidence threshold, customer confirmation and coverage flags.

### Modified Capabilities
None. This change uses `claim-lifecycle`, `platform-operations` and `access-roles` from `add-platform-foundation` as they are.

## Contracts

| Contract | Publisher | Consumers |
|---|---|---|
| Draft summary: draft ID, confirmed facts, confirmed components, policy version, uncertainties, status, provenance | T2 | T3, T4 |
| Incident AI: extraction turn and classification (`/api/incident-ai`) | T2 (Python) | T2 (C#) only |
| Policy lookup by incident date | T1 | T2 (consumed; mock until Day 20) |
| Component categories and the `classification.min_confidence` setting | T5 | T2 (consumed) |

It consumes BR-INC-01 to BR-INC-08, BR-COV-02, BR-COV-03, BR-COV-06, BR-POL-02 and BR-POL-03.

## Out of Scope

- Identification, OTP and the policy view (T1). Document checklists and submission (T3). Routing and decisions (T4).
- Coverage amounts and eligibility decisions. T2 only flags a possible coverage issue.
- Any change to the shared lifecycle: expired drafts are deleted, so no new state is needed.

## Impact

- **Code:** the Incidents module in `src/api`, the `incident_ai` package in `src/ai`, and the T2 chat step and manual form in `src/web`.
- **Data:** four tables in the `incidents` schema (EF Core), graph state in the AI schema (Alembic). The shared `claim` and `claim_component` rows are written only through the lifecycle rules.
- **Docs:** BR-INC-06 to BR-INC-08 added to the assumed business rules, and BR-INC-01 clarified.
