# Team ownership

Source: Three-Sprint Plan and Trainee Assignment, section 7. Each trainee owns one vertical
slice end to end: Angular screens, C# endpoints and persistence, and Python AI.

## Work packages

| Trainee | Name / GitHub | Module | Capabilities |
|---|---|---|---|
| T1 | @MohammedAlkahali _(left on 28 Dec; work reassigned below)_ | Identity, vehicle and policy retrieval; RAG | customer-identity, policy-retrieval, registry-integration, policy-assistant |
| T2 | @6qzr | Incident conversation, classification and draft | incident-draft, incident-extraction, claim-classification |
| T3 | @yarubalshabibi-hub (joined in Week 2) | Document intelligence, completeness and claim receipt | document-checklist, document-intelligence, claim-submission |
| T4 | @baraah34 | Personnel tracker, approvals, department workflow, MCP copilot | personnel-workflow, personnel-copilot |
| T5 | @Mohammed98112 | Administration, configuration, n8n, reporting, notifications | platform-configuration, workflow-notifications, management-reporting |
| All | — | Shared foundation | claim-lifecycle, platform-operations, access-roles |

## Dependency contracts

Each contract is published by **Day 5 (Thu 10 Dec 2026)** with a mock and sample payloads. A
working real endpoint is due by **Day 20 (Thu 31 Dec 2026)**.
The current list, the sign-off and the rules for changing a contract after the freeze are in
[docs/design/contracts.md](../design/contracts.md).

| Interface owner | Consumers | Contract |
|---|---|---|
| T1: identity and policy | T2, T3, T4 | Verified session scope; reporter, vehicle and policy IDs; policy lookup by incident date; cited policy search |
| T2: incident draft | T3, T4 | Draft ID, confirmed facts, selected components, policy version, uncertainties, status, provenance |
| T3: documents and receipt | T4, T5 | Checklist, document results, permitted evidence URLs; idempotent claim-received event with reference and status |
| T4: personnel workflow | T5, T1 (customer UI) | Supervisor and department queues, component status, authorized transitions with reason, actor and event |
| T5: rules and events | T1–T4 | Products, categories, document and routing rules; notification event schema, delivery status, metrics |

## Integration pairs

| Owner | Works most closely with |
|---|---|
| T1 | T2 for verified context; T4 for policy tools |
| T2 | T1 for policy selection; T3 for confirmed components |
| T3 | T2 for the draft; T4 for received claims |
| T4 | T3 for intake; T5 for workflow events |
| T5 | T1–T4 for rules, events and metrics |

## Weekly role rotation

Everyone keeps their own module while holding a role.

| Week | Dates | Team lead | Architecture | Integration | Release | Backlog |
|---|---|---|---|---|---|---|
| 1 | 6–10 Dec | T1 | T2 | T3 | T4 | T5 |
| 2 | 13–17 Dec | T2 | T3 | T4 | T5 | T1 |
| 3 | 20–24 Dec | T3 | T4 | T5 | T1 | T2 |
| 4 | 27–31 Dec | T2 | T5 | T4 | T2 | T3 |
| 5 | 3–7 Jan | T2 | T5 | T4 | T2 | T3 |
| 6 | 10–14 Jan | T2 | T5 | T4 | T2 | T3 |

From week 4 the roles stop rotating: T1 has left, and T2 keeps the team lead and the release
(images and deployment), which every gate depends on.

## After T1 left (28 Dec)

T2 owns everything a gate depends on and everything other teams build on. The others keep their
own modules and take some of T1's and T2's feature work.

| Work | Owner | Gate |
|---|---|---|
| Docker images for API, AI service and web app, published by CI | T2 | Day 20 |
| Shared AI setup: LiteLLM and the AI service pattern every module reuses | T2 | Day 20 |
| Contract freeze and hand-off sign-off | T2 | Day 20 |
| Identity, sign-in and policy code (T1's module) and its QA scenarios | T4 | Day 25 |
| Security tests across modules: unauthorized access, prompt injection, AI or registry outage | T2 (each owner writes the tests for their endpoints) | Day 25 |
| Final demo script and clean-machine rehearsal | T2 | Day 30 |
| Customer claim-status screen (was T1's customer UI) | T4 | Day 25 |
| AI pulls the date and place from the customer's story (T2's module) | T4 | Day 25 |
| Arabic and mixed text in the chat (T2's module) | T5 | Day 25 |
| Coverage table (BR-COV-02) | T5 | Day 25 |
| Policy assistant: answers questions about the customer's policy with citations (RAG, full scope) | T2 | Day 25 |
| AI component suggestion, contract and build (BR-INC-08) | T2 | Day 20 contract, Day 25 build |

## Milestones

| Day | Date | Gate |
|---|---|---|
| 5 | Thu 10 Dec | Scope and fictional rules approved; contracts, schema ownership, UI conventions and repo setup signed; .NET and Python skeletons run |
| 10 | Thu 17 Dec | Five modules run independently with mock AI and neighbouring mocks |
| 15 | Thu 24 Dec | Each module demonstrates real configured AI through LiteLLM |
| 20 | Thu 31 Dec | Interfaces frozen, images published, handoffs signed |
| 25 | Thu 7 Jan | Integrated release candidate; QA runs the happy path and critical exception paths |
| 30 | Thu 14 Jan | Clean-machine deploy from published images; final demo; individual defence |

## QA acceptance scenarios by owner

| Scenario | Owner(s) |
|---|---|
| Identity + OTP, policy-only session | T4 |
| Multiple vehicles and historical policy | T4 |
| English/Arabic, draft resume, corrections, multi-component | T2 / T5 |
| Checklist, invalid/valid uploads, verification pending | T3 / T5 |
| Claim receipt and supervisor queue | T3 / T4 / T5 |
| Return, forward, department decision, closure | T4 / T5 |
| LLM/registry outage, prompt injection, unauthorized access | T2 (lead), T3, T4 |
| Duplicate webhook, dashboard, clean deployment | T5 / team |

Defect severity: **P0** stop release · **P1** fix before release · **P2** fix if capacity
allows · **P3** backlog. QA retests every fixed P0 and P1.
