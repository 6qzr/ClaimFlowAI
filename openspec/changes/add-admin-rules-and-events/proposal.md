# Proposal

## Why

Every other module needs T5's rules before Day 20: T2 needs claim categories and the classification threshold, T3 needs document rules, and T4 needs routing and escalation settings. Customers also need to hear about their claim, and managers need numbers. Without an approved contract for the rules, the notification events and the metrics, the other four trainees build against guesses.

**Owner:** T5 (administration, configuration, n8n automation, reporting and notifications). **Counterparts:** T1 (customer ID type, staff users), T2 (categories, `classification.min_confidence`), T3 (document rules, `claim.received`), T4 (routing rules, status events, escalation, supervisor assignments).

## What Changes

- **Configuration:** an administrator manages departments, staff users, products, claim categories, document rules, routing rules and settings. Departments, users, products and categories are switched off, never deleted. The configuration endpoints already exist (#71); this change adds the screens and the role check.
- **Notifications:** claim events create one message per recipient in a simulated customer inbox, with a delivery log. Delivery is retried up to 3 times. A repeated event creates nothing new. No real SMS or email is sent.
- **Event stubs:** until T3 and T4 publish real events, T5 raises sample events from a stub so the inbox, the delivery log and the n8n flow can be demonstrated.
- **Reporting:** a management viewer sees volume, outstanding, aging and workload, counted by C# on request. An AI summary describes those numbers and never adds new ones.
- **Screens:** an administration area and a management dashboard in the Angular app.

## Capabilities

### New Capabilities
- `platform-configuration`: administrator-managed records, rules and settings, and how other modules read them.
- `workflow-notifications`: events, the customer inbox, the delivery log, retries and deduplication.
- `management-reporting`: the four metrics, their filters and the AI summary.

### Modified Capabilities
None. This change uses `claim-lifecycle`, `access-roles` and `platform-operations` from `add-platform-foundation` as they are.

## Contracts

| Contract | Publisher | Consumers |
|---|---|---|
| Categories, document rules, routing rules and settings (read) | T5 | T2, T3, T4 |
| Event envelope (`contracts/events/envelope.schema.json`) | Foundation (task 3.1) | T3, T4, T5 |
| Event types and payloads | T3 and T4 (publishers) | T5 |
| Customer inbox (`GET /api/admin/notifications`) | T5 | T1 chat frame |
| Metrics (`GET /api/admin/metrics/*`) | T5 | Management dashboard |
| Report summary (`/api/ops-reporting`) | T5 (Python) | T5 (C#) only |
| Claim tables, read-only | Shared | T5 |
| Open assignments by department and supervisor (read) | T4 | T5 (open question 7) |

It consumes BR-WF-03 to BR-WF-05, BR-NOT-01, BR-NOT-02, BR-DOC-01, BR-DOC-02 and BR-ROLE.

## Out of Scope

- Sign-in and tokens (foundation, task 2.7). Role checks wait for them.
- Real SMS or email, and any claim decision. An administrator configures but never decides.
- Applying routing and escalation: T4 applies the rules, and T5 only stores them (open question 3).
- Coverage schedules and policy versions (open question 4).
- The n8n workflows, the daily digest and the AI summary, which come in Sprint 2.

## Impact

- **Code:** the Administration module in `src/api`, the `ops_reporting` package in `src/ai`, the admin and management screens in `src/web`, and the workflows in `n8n/`.
- **Data:** the `admin` schema (EF Core), `report_run` in the AI schema (Alembic). T5 reads `claim` and uses `outbox_event` and `processed_event`, which are shared.
- **Docs:** `docs/design/t5-data-models.md` and the contracts under `contracts/`.
