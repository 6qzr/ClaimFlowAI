# Tasks

Shared work, coordinated by the Week 1 architecture (T2), integration (T3) and release (T4) roles.

## 1. Days 2-3: Repository and service skeletons

- [x] 1.1 [infra] Create `src/api` (.NET 10 solution, one module folder per T1–T5) with health endpoints
- [x] 1.2 [infra] Create `src/ai` (FastAPI, Python 3.12, one package per T1–T5) with health endpoints
- [x] 1.3 [infra] Create `src/web`: Angular shell with the customer chat landing (shared chat frame for T1–T3 steps), a separate staff login, and one dashboard area per staff role (D8)
- [ ] 1.4 [infra] Add `deploy/compose.yaml`: Postgres 16 + pgvector, API, AI, web, LiteLLM, n8n, all with health checks
- [ ] 1.5 [infra] Add CI: build and test API, AI and web, then `openspec validate --strict`
- [ ] 1.6 [docs] Verify: `docker compose up` shows every service healthy (screenshot) and CI is green on a PR

## 2. Days 3-4: Cross-cutting conventions

- [ ] 2.1 [api] Correlation-ID middleware, RFC 9457 error handler and log masking
- [ ] 2.2 [ai] The same three conventions in FastAPI
- [ ] 2.3 [api] Idempotency filter backed by `idempotency_record`
- [ ] 2.4 [api] Shared tables migration: claim, component, audit, outbox, processed_event, idempotency
- [ ] 2.5 [api] Transition policy table (D1) with audit writing and the human-only rule
- [ ] 2.6 [api] Outbox dispatcher with retry, and event deduplication
- [ ] 2.7 [api] Token service, role and scope authorization handlers, and the ai-service client credential (signing-key setup: T4)
- [ ] 2.8 [docs] Verify: API examples for `invalid_transition`, a repeated idempotency key, a denied AI-service write and an out-of-scope "not found"

## 3. Days 4-5: Contracts and sign-off

- [ ] 3.1 [docs] Write `contracts/openapi/common.yaml` and `contracts/events/envelope.schema.json`
- [ ] 3.2 [docs] Add sample events and `contracts/samples/lifecycle.json`; start a Prism mock
- [x] 3.3 [docs] Resolve the design open questions with the PO and team (done 7 Dec, see design.md)
- [ ] 3.4 [docs] Verify: T1–T5 approve this change's PR (the Day 5 sign-off)
