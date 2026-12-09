# Design

## Context

The repository has specs and docs but no code yet. Each module owner starts real work on Day 6, so these conventions must exist as code, contracts and mocks by Day 5. The constraints come from the project context: .NET owns business data and decisions, Python owns AI data, and the AI must never decide.

## Goals / Non-Goals

**Goals:** one lifecycle, one error format, one tracing scheme and one role model that every module reuses; a running skeleton of all services by Day 5.

**Non-Goals:** module features, routing rules, real identity providers, and publishing images to Docker Hub.

## Decisions

**D1: Transitions are a table in the API, not spread through module code.** A single policy table maps (from, to, role) to allowed or denied, and every module calls it. The alternative, a check in each endpoint, drifts between modules.

**D2: The error body follows RFC 9457 (problem details).** It adds the fields `code` and `correlationId`. ASP.NET Core and FastAPI can both produce it, and clients handle a single format.

**D3: Headers.** `X-Correlation-ID` is a UUID. `Idempotency-Key` is client-generated, and the API stores key, request hash and response for 24 hours in `idempotency_record`. If the same key arrives with a different body, the API returns `409 idempotency_conflict`.

**D4: Events go through a transactional outbox.** The API writes the state change and an `outbox_event` row in one transaction, and a background dispatcher posts it to n8n. This guarantees at-least-once delivery, and consumers deduplicate by `eventId`, as the platform-operations spec requires. Posting directly to n8n would lose events when n8n is down.

**D5: Tokens.** The API issues signed JWTs carrying `role`, `scope` (customer ID or policy ID), `department` and the session expiry. T1 issues customer tokens and T4 issues personnel tokens, both through one shared token service. The AI service uses a client-credential token with the `ai-service` role. **T4 sets up the signing key**: its configuration through `.env`, its rotation note, and the dev key for Compose. T4 is the first consumer (personnel authentication on Day 3) and is the Week 1 release coordinator, while T1 carries the team-lead role that week.

**D6: Timeouts.** Registry calls time out after 5 s, AI extraction requests after 30 s, and LLM calls through LiteLLM after 60 s. Retries use exponential backoff (0.5 s, 1 s, 2 s) and only cover timeouts and 5xx responses.

**D7: Customer-visible status map** (accepted by the PO). Draft → "Draft"; Documents pending → "Documents needed"; Received, Supervisor review and Departmental processing → "In review"; Awaiting information → "Action needed"; Resolved → "Decision made"; Closed → "Closed".

**D8: Web entry points** (trainer requirement; details decided 7 Dec). The Angular shell owns the customer chat frame at `/`: the message list, the input box, quick-reply buttons, and hand-off from one step to the next. T1 (identification, OTP, policy), T2 (incident) and T3 (documents, submission) each register their own chat steps, so no module edits another's code. Staff use `/staff/login`, then land on their role's dashboard: supervisor and department officer (T4), administrator and management viewer (T5).

**D9: One database context and one schema per API module** (7 Dec). Each module has its own EF Core context, derived from `ModuleDbContext` in the shared kernel, on the one PostgreSQL database. The schema is named after the module's route prefix (`identity`, `incidents`, `documents`, `personnel`, `admin`), and the module keeps its own `__ef_migrations_history` table inside that schema, so owners add migrations without touching anyone else's. Tables and columns are snake_case. The API applies pending migrations at startup when `Database:MigrateOnStartup` is true (Compose sets it). The shared tables of task 2.4 get their own `business` context. A single context for all modules would put every owner's migrations in one history and cause merge conflicts each week.

### Data ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `claim`, `claim_component` | API | business | Shared: any change needs approval from T2, T3 and T4 |
| `claim_audit_entry` | API | business | Shared (written through the D1 policy) |
| `outbox_event`, `processed_event` | API | business | Shared |
| `idempotency_record` | API | business | Shared |
| Module tables | API or AI | per module | Module owner |

### Published contracts

| Contract | File | Mock until Day 20 |
|---|---|---|
| Error body, standard headers, `/health/live` and `/health/ready` | `contracts/openapi/common.yaml` | Shared Prism mock |
| Event envelope | `contracts/events/envelope.schema.json` | Sample events in `contracts/samples/events/` |
| Status values and transitions | `contracts/openapi/common.yaml` (enums) | Static fixture `contracts/samples/lifecycle.json` |
| Chat step hand-off (D8) | `src/web` shell interface | A demo step in the shell |

### ASSUMED rules used

BR-WF-06 (master resolution), BR-ROLE (roles), BR-ID-01/02 (customer scopes), BR-NOT-02 (deduplicated delivery).

## Risks / Trade-offs

- **Shared tables become a bottleneck.** Mitigation: they stay small, and modules keep their own data in their own tables, linked by `claim_id`.
- **At-least-once delivery means duplicates.** This is accepted: the deduplication rule makes it safe.
- **The prototype's tokens are not production grade.** This is accepted for a training prototype, and the limitation will be documented.

## Resolved Questions

1. (PO, 7 Dec) The customer-visible labels in D7 are accepted.
2. (Team lead, 7 Dec) T4 sets up the token-signing key. Rule applied: give the work to the owner whose module needs it, and if that is unclear, to whoever has the least load. See D5.
3. (Trainer and T2, 7 Dec) Customers start in a chat that also handles identification and OTP; staff use a separate login and role dashboards. See D8.
4. (T2 as architecture coordinator, 9 Dec) Default deny: every API endpoint needs a valid token unless it calls `AllowAnonymous()` (health checks, sign-in and OTP steps). The shared kernel defines one named policy per role group; each owner puts the policy on their own route group, so no module edits another's endpoints. Customer records are read through one shared scope filter, and a missing or out-of-scope record answers `404` with code `not_found`. Task 2.7b.

## Open Questions

1. Does the senior supervisor get a dashboard of their own, or use the supervisor dashboard with all queues? Not decided; D8 does not specify one.
2. UI look and components: component library, colours and layout. The team agrees them as the "shared UI conventions" at the Day 5 sign-off. Until then the shell uses minimal placeholder styling.
3. Which service identity does n8n use to call the API, for example to create a notification (`POST /api/admin/notifications`)? The access-roles spec defines only the AI service identity, so n8n would have no allowed role. Raised by T5 in #61; to decide at the Day 5 sign-off together with task 2.7 (tokens).
4. How does one API module use another module's data in the same process, for example T4 checking a staff user or department owned by T5? Calling the other module's HTTP endpoints needs a caller identity that no role provides; an in-process contract (an interface each owner publishes) avoids that. Raised in the review of #63; to decide at the Day 5 sign-off.
