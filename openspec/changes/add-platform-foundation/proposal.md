# Proposal

## Why

Five trainees will build their modules in parallel from Day 6. Unless they first agree how a claim moves through its states, how services report errors and retries, and who may see what, each module will invent its own version and integration on Day 21 will fail. The sprint plan requires these shared contracts to be signed by Day 5.

**Owner:** Shared, drafted by T2 as the Week 1 architecture coordinator. **Counterparts:** all of T1–T5 must approve, because each one consumes these contracts.

## What Changes

- Define the **claim lifecycle**: the master claim states, the allowed transitions, per-component status, and an append-only audit trail. Only humans make the decisions.
- Define **platform operations** shared by the .NET API and the FastAPI service: correlation IDs, a standard error format, idempotency for repeatable requests and events, bounded timeouts and retries, health checks, persistence that survives an AI outage, and secret-free logging.
- Define **access roles**: the role set, server-side enforcement of each role's data scope, and a read-only service identity for the AI service. Also the web entry points: customers start in a chat, and staff sign in separately and land on their role's dashboard.

## Capabilities

### New Capabilities
- `claim-lifecycle`: master claim states and transitions, component statuses, the audit trail, and the rule that decisions are human-only.
- `platform-operations`: cross-service conventions for tracing, errors, idempotency, resilience, health and logging.
- `access-roles`: roles, data scopes and how they are enforced, including service-to-service limits.

### Modified Capabilities
None. This is the first change.

## Contracts

| Contract | Publisher | Consumers |
|---|---|---|
| Claim and component status values, plus the transition table | Shared | T2, T3, T4, T5, customer UI |
| Audit entry shape (actor, role, time, from, to, reason, correlation ID) | Shared | T4, T5 |
| Error body, `X-Correlation-ID` and `Idempotency-Key` headers | Shared | All services and the web app |
| Event envelope (event ID, type, time, correlation ID, claim ID, version, payload) | Shared | T3, T4, T5, n8n |
| Role and scope claims in the session token | Shared (issued by T1 for customers, by T4 for personnel) | All modules |
| Chat step hand-off in the web shell | Shared | T1, T2, T3 |

It consumes `docs/product/assumed-business-rules.md` (BR-WF-06, BR-ROLE, BR-ID-01, BR-ID-02, BR-NOT-02).

## Out of Scope

- Module behavior: verification, incident conversation, documents, routing decisions, configuration screens. Each owner's change covers its own.
- Department routing rules and escalation timing, which belong to T4 and T5.
- Docker Hub publishing and release pipelines (Sprint 3). Only local Compose and CI checks are included here.
- Real identity providers. Tokens are issued by the prototype itself.

## Impact

- **Code:** cross-cutting middleware and shared tables in `src/api`, the matching middleware in `src/ai`, the Angular shell in `src/web`, and the Compose and CI skeleton in `deploy/` and `.github/`.
- **Contracts:** `contracts/openapi/common.yaml` and `contracts/events/envelope.schema.json`.
- **Data:** shared business tables for claims, components, audit, outbox and idempotency (EF Core). No AI tables.
