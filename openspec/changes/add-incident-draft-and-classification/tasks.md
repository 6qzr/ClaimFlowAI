# Tasks

All tasks belong to T2. Days follow the three-sprint plan and the board issues.

## 1. Days 3-5: Entities, skeletons and contracts

- [ ] 1.1 [api] Add `incident_draft`, `incident_fact`, `incident_message` and `component_suggestion` to `IncidentsDbContext` with their first migration (Day 3, #15)
- [ ] 1.2 [api] Map the draft endpoints in `IncidentsModule` returning fixed sample data (Day 3, #15)
- [ ] 1.3 [web] Add the T2 chat step and the manual form skeleton with mock data (Day 4, #20)
- [ ] 1.4 [docs] Write `contracts/openapi/incidents.yaml`, `contracts/openapi/incident-ai.yaml` and the sample payloads; start the Prism mock (Day 5, #25)
- [ ] 1.5 [docs] Agree the policy-by-date shape with T1 (open question 1); category codes agreed with T5 on 7 Dec
- [ ] 1.6 [docs] Verify: the migration runs in Compose, the mock answers the draft summary, and T3 and T4 approve the contract (API example and log)

## 2. Days 6-10: Draft journey with mock AI

- [ ] 2.1 [api] Create, save and resume drafts within the session scope; out-of-scope requests return not found (Day 6, #30)
- [ ] 2.2 [api] Manual facts and the editable summary, with `draft_locked` after Documents pending (Day 7, #35)
- [ ] 2.3 [web] Editable summary and manual form connected to the API (Day 7, #35)
- [ ] 2.4 [api] Incident date confirmation and the policy-by-date lookup against T1's mock (Day 8, #40)
- [ ] 2.5 [api] Component confirmation against configured categories, coverage flag and ±2-day duplicate alert (Day 9, #45)
- [ ] 2.6 [api] Leaving the draft (foundation transition, components, audit) and the daily expiry job
- [ ] 2.7 [docs] Verify: demo of draft, edit, resume and confirm components (Day 10, #50; screenshot and API example)

## 3. Days 11-15: Real incident AI

- [ ] 3.1 [ai] Pydantic extraction models and the `/turns` endpoint with the canned stub replaced (Day 11)
- [ ] 3.2 [ai] LangChain extraction through LiteLLM, with English, Arabic and mixed text (Day 12)
- [ ] 3.3 [ai] LangGraph state, checkpoint table (Alembic) and follow-up branching (Day 13)
- [ ] 3.4 [ai] Classification node, threshold and conditional paths (Day 14)
- [ ] 3.5 [docs] Verify: bilingual extraction, follow-up and classification demo with real model calls (Day 15; log)

## 4. Days 16-20: Hardening and hand-off

- [ ] 4.1 [ai] Corrections, unknowns and semantic duplicate comparison (Day 16)
- [ ] 4.2 [api] Connect the real graph to draft persistence; AI outage leads to the manual form (Day 17)
- [ ] 4.3 [docs] Verify: AI-failure fallback, historical policy recomputation and prompt-injection scenario; T3 signs the hand-off (Days 18-20; log and demo)
