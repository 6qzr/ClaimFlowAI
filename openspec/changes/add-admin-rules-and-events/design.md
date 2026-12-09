# Design

## Context

T5 holds the rules the other modules read and the messages customers receive. The data models are in `docs/design/t5-data-models.md` (#12) and the configuration endpoints are merged (#71). This change adds the screens, the event contract and the metrics.

## Goals / Non-Goals

**Goals:** rules that an administrator changes without a release, a notification that is never lost or sent twice, and numbers that are the same every time they are asked for.

**Non-Goals:** claim decisions, real SMS or email, sign-in, and applying routing (T4).

## Decisions

**D1: Configuration is data, not code.** Departments, categories, document rules, routing rules and settings are rows in the `admin` schema. A change takes effect on the next read. Departments, users, products and categories are switched off, never deleted, because old claims still refer to them. Document rules and routing rules are changed in place, and settings are never removed (`409 in_use` when a department still has routing rules).

**D2: Events use the shared envelope and the shared outbox.** A module saves its change and an `outbox_event` row in one transaction. A dispatcher posts the event to n8n, so a claim is never lost when n8n is down. The envelope is `eventId`, `type`, `occurredAt`, `correlationId`, `claimId`, `version`, `payload`.

**D3: The database refuses a duplicate.** `notification` is unique on (`event_id`, `recipient_id`), so a repeated event returns the existing notification (BR-NOT-02). Each try is a `delivery_attempt` row; one first try plus up to 3 retries with backoff, then `failed`. A failed delivery never changes the claim.

**D4: Metrics are counted by C# on request.** No metric tables, so a number cannot go stale. T5 reads the shared claim tables through the shared business context, read-only (open question 2). Department and supervisor figures need assignments, which are in T4's schema; T5 does not read it (D9) and asks T4 for a read contract (open question 7). Drafts are excluded.

**D5: The AI only describes numbers.** C# sends the computed metrics to `/api/ops-reporting`. The reply is a structured result, and C# rejects any number that is not in the input. If the AI is down the dashboard still shows the numbers and the run is stored as `ai_unavailable` (`report_run`).

**D6: Event stub first.** Until T3 and T4 publish real events, a stub endpoint in the Administration module creates sample events in the same envelope. T3 and T4 switch to their real events later without a contract change. The stub is removed in task 4.2.

### Data ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `department`, `staff_user`, `product`, `claim_category`, `document_type`, `document_rule`, `routing_rule`, `setting` | API | admin | T5 |
| `notification`, `delivery_attempt` | API | admin | T5 |
| `report_run` | AI | AI schema | T5 (Alembic) |
| `claim`, `claim_component`, `outbox_event`, `processed_event` | API | business | Shared; T5 reads or uses them |

### Roles per endpoint

| Endpoint | Role |
|---|---|
| Configuration reads and writes under `/api/admin` | Administrator |
| Category, rule and routing reads by T2, T3, T4 | Their module (open question 8 on how) |
| `GET /notifications` | Customer, own messages only |
| `POST /notifications` | Automation identity (open question 6) |
| `GET /metrics/*` | Management viewer |

### Published contracts

| Contract | File | Mock until Day 20 |
|---|---|---|
| Configuration and notifications (`/api/admin`) | `contracts/openapi/admin.yaml` | Prism mock with the sample payloads |
| Event envelope and types | `contracts/events/` | Sample events from the stub |
| Report summary (`/api/ops-reporting`) | `contracts/openapi/ops-reporting.yaml` | Canned summary |

### Event types

| Type | Publisher | T5 action |
|---|---|---|
| `claim.received` | T3 | Notify the customer |
| `claim.documents_requested` | T4 | Notify the customer |
| `claim.status_changed` | T4 | Notify with the customer label |
| `claim.closed` | T4 | Notify the customer |
| `component.routed` | T4 | Department assignment workflow |
| `claim.escalated`, `claim.info_reminder_due` | To agree (question 3) | Escalation and reminder workflows |

## ASSUMED business rules used

BR-DOC-01, BR-DOC-02, BR-WF-03, BR-WF-04, BR-WF-05, BR-NOT-01, BR-NOT-02 and BR-ROLE, all ASSUMED v0.1.

## Open questions

1. (PO) Windscreen needs "a damage photograph" (BR-DOC-01) but damage photographs need at least 2 (BR-DOC-02). The seed uses 2.
2. (T2, PO) Metrics read the claim tables directly. Confirm at the Day 5 sign-off.
3. (T4) Who applies routing and escalation, and who detects an overdue claim?
4. (T1, PO) Who manages coverage schedules and policy versions? Not modelled here.
5. (PO) Does a rule change affect claims already in progress?
6. (T4, T2) Which service identity does n8n use? Foundation open question 3 (#64).
7. (T4) Read contract for open assignments by department and supervisor (`personnel.claim_assignment`), so the department filter and workload can be counted without reading T4's schema. Needed before the Day 5 sign-off.
8. (T2, T3, T4) Do modules read categories and rules through an in-process interface or these endpoints? No role lets one module call another's endpoints. Foundation open question 4 (#64), to settle at the Day 5 sign-off.
