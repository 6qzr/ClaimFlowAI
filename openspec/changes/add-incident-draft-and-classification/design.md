# Design

## Context

T2 sits between T1 (the verified customer, vehicle and policy) and T3 (documents). The customer talks in the shared chat frame (foundation D8); T2's chat step owns the conversation from "what happened?" until the components are confirmed. The API owns the draft and every confirmation. The AI service only suggests facts, questions and components.

## Goals / Non-Goals

**Goals:** a draft that never loses what the customer said, facts with provenance, a confirmed component list for T3, and a manual path whenever AI fails.

**Non-Goals:** coverage decisions, documents, routing, and semantic duplicate matching (Sprint 2, Day 16).

## Decisions

**D1: The draft is the claim in state Draft.** The foundation lifecycle creates a `claim` row in Draft when reporting starts. T2's tables hang off its `claim_id`, so the draft ID is the claim ID and T3 and T4 need no mapping.

**D2: Facts are rows, not columns.** `incident_fact` stores one row per fact name with `value`, `state` (unknown, extracted, confirmed), `source` (customer, ai), `source_text` and `confidence`. New facts need no migration, the summary shows provenance, and "unknown" is explicit rather than a null.

**D3: The API calls the AI; the AI never calls back.** Each turn, the API sends the message, the session date, the timezone and the current facts to the AI service and stores the answer. The AI service never reads business tables (project context). Timeout 30 s with the shared retries (foundation D6); on failure the API returns the saved draft with `aiStatus: unavailable` and the web shows the manual form.

**D4: One LangGraph flow per turn.** Nodes: extract → check missing → ask follow-up, or classify when the required facts are present. State is checkpointed in the AI schema by draft ID. All model calls use the `claimflow-chat` alias through LiteLLM, and every output is a Pydantic model.

**D5: Leaving the draft is one transaction.** The API checks BR-INC-06, creates one `claim_component` per confirmed component in Pending routing, moves the claim to Documents pending through the shared transition policy (foundation D1), and writes the audit entry. From then on T2's endpoints reject edits with `409 draft_locked` (BR-INC-07).

**D6: Expiry is a daily job in the Incidents module.** It deletes drafts whose `last_activity_at` is over 30 days old, with their facts, messages, suggestions and Draft claim, and asks the AI service to delete the graph state.

### Data ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `incident_draft` (claim_id, reporter_id, vehicle_id, policy_id, policy_version_id, policy_status, duplicate_of, last_activity_at) | API | incidents | T2 |
| `incident_fact` (claim_id, name, value, state, source, source_text, confidence) | API | incidents | T2 |
| `incident_message` (claim_id, seq, author, text, created_at) | API | incidents | T2 |
| `component_suggestion` (claim_id, category, confidence, reason, uncertainties, status) | API | incidents | T2 |
| `claim`, `claim_component` | API | business | Shared (written through D5 only) |
| `incident_graph_state` (draft_id, checkpoint, model, updated_at) | AI | AI schema | T2 (Alembic) |

### Published contracts

| Contract | File | Mock until Day 20 |
|---|---|---|
| `GET /api/incidents/drafts/{id}`: draft summary for T3 and T4 (facts, components, policy version, uncertainties, status, provenance) | `contracts/openapi/incidents.yaml` | Prism mock + `contracts/samples/incidents/draft-summary.json` |
| Customer endpoints: `POST /drafts`, `GET /drafts?open=true`, `POST /drafts/{id}/messages`, `PUT /drafts/{id}/facts/{name}`, `POST /drafts/{id}/classification`, `PUT /drafts/{id}/components`, `POST /drafts/{id}/confirm` | `contracts/openapi/incidents.yaml` | Same Prism mock |
| `POST /api/incident-ai/turns` and `POST /api/incident-ai/classify` (internal, API only) | `contracts/openapi/incident-ai.yaml` | A canned-response stub in `incident_ai` until Day 11 |

Repeatable writes (`POST /drafts`, `POST /confirm`) take an `Idempotency-Key`. Errors follow the foundation problem format with codes `draft_locked`, `incident_incomplete`, `invalid_category` and `ai_unavailable`.

### Sample input and output

`POST /api/incidents/drafts/{id}/messages` on Mon 7 Dec 2026:

```json
{ "text": "Yesterday evening a car hit mine while it was parked at City Centre Muscat" }
```

```json
{
  "draftId": "6f1c2b9e-0000-4000-8000-0000000000c1",
  "status": "Draft",
  "aiStatus": "ok",
  "facts": [
    { "name": "incident_date", "value": "2026-12-06", "state": "extracted", "source": "ai", "sourceText": "Yesterday evening", "confidence": 0.92 },
    { "name": "location", "value": "City Centre Muscat", "state": "extracted", "source": "ai", "sourceText": "at City Centre Muscat", "confidence": 0.95 },
    { "name": "parked_or_moving", "value": "parked", "state": "extracted", "source": "ai", "sourceText": "while it was parked", "confidence": 0.97 },
    { "name": "other_parties", "value": null, "state": "unknown", "source": "ai", "sourceText": null, "confidence": null }
  ],
  "reply": "Was that Sunday 6 December? And did you get the other driver's details?",
  "missing": ["description", "other_parties"],
  "duplicateAlert": null
}
```

### Consumed contracts

| Contract | Owner | Until it is real |
|---|---|---|
| Session scope: reporter, vehicle and policy IDs | T1 | Development token from the foundation |
| Policy version by incident date, with its product | T1 | `contracts/samples/policy-by-date.json` fixture |
| Active categories and `classification.min_confidence` | T5 | Seeded constants matching T5's seed list |

### ASSUMED rules used

BR-INC-01 to BR-INC-08, BR-COV-02, BR-COV-03, BR-COV-06, BR-POL-02, BR-POL-03.

## Risks / Trade-offs

- **Facts as rows are harder to query.** Accepted: the summary always reads them per draft, and metrics exclude drafts.
- **Deleting expired drafts loses abandoned reports.** Accepted (decided 7 Dec); nothing was submitted.
- **The threshold may hide a correct suggestion.** The customer can still pick any category manually.

## Resolved Questions

1. (T2, 7 Dec) An expired draft is deleted. No new lifecycle state (BR-INC-01).
2. (T2, 7 Dec) Leaving the draft needs a confirmed date, a location, a description and one component (BR-INC-06).
3. (T2, 7 Dec) Facts and components lock in Documents pending (BR-INC-07).
4. (T2, 7 Dec) Suggestions under 0.6 are not offered; Other / uncertain is (BR-INC-08).

## Open Questions

1. (T5) Category codes: this design uses `own_vehicle_damage`, `third_party_damage`, `windscreen`, `fire`, `theft`, `flood`, `roadside_assistance`, `other_uncertain`; PR #61 proposes shorter names. Agree one list before Day 5.
2. (T1) Does the policy-by-date lookup return the product and its covered components, or does T2 read coverage from T5's configuration?
3. (T4) May supervisors read the customer's chat messages, or only the summary?
4. (PO) Confirm the 0.6 threshold and the ±2-day duplicate window.
