# Tasks

All tasks belong to T3. While T3 is away in Week 1, T2 covers tasks 1.1 and 1.2 at the coordinator's request; T3 reviews them on return. Days follow the three-sprint plan and the board issues.

## 1. Days 2-5: Entities, storage and contracts

- [x] 1.1 [api] Add the five `documents` tables to a `DocumentsDbContext` with their first migration, after the shared business tables (foundation task 2.4) (Day 3, #16)
- [x] 1.2 [api] `IDocumentStorage` with the private-volume implementation, content-type sniffing and checksum (Day 3, #16)
- [ ] 1.3 [web] T3 chat step: checklist and upload UI with mock results (Day 4, #21)
- [ ] 1.4 [docs] Write `contracts/openapi/documents.yaml`, `contracts/openapi/document-ai.yaml`, `contracts/events/claim.received.schema.json` and the samples; start the Prism mock (Day 5, #26)
- [ ] 1.5 [docs] T3 reviews this change and answers open question 8; agree open question 6 with T1
- [ ] 1.6 [docs] Verify: the migration runs in Compose, the mock returns a checklist, and T4 and T5 approve the contracts (API example and log)

## 2. Days 6-10: Checklist, uploads and submission with mock AI

- [ ] 2.1 [api] Secure upload with type, size and count limits from T5's settings; out-of-scope requests return not found (Day 6, #31)
- [ ] 2.2 [api] Combined checklist from confirmed components and T5's rules, and replacement with versions (Day 7, #36)
- [ ] 2.3 [web] Checklist with per-document status and reason, upload and replace (Day 7, #36)
- [ ] 2.4 [api] Background analysis with the stubbed document AI and the D3 status mapping (Day 8, #41)
- [ ] 2.5 [api] Submission: completeness or exception, reference, Received transition, audit and `claim.received` in the outbox (Day 9, #46)
- [ ] 2.6 [web] Submit step with the exception request and the "received, not approved" acknowledgement (Day 9, #46)
- [ ] 2.7 [docs] Verify: demo of files, checklist and mock submission, including a retried submit (Day 10, #53; screenshot and API example)

## 3. Days 11-15: Real document AI

- [ ] 3.1 [ai] `document_ai` FastAPI models and file processing (PDF pages, images) with the service credential (Day 11)
- [ ] 3.2 [ai] Field extraction from PDF and images through LiteLLM (OCR or vision), Pydantic-validated (Day 12)
- [ ] 3.3 [ai] Document type, field completeness and source page evidence (Day 13)
- [ ] 3.4 [ai] Consistency checks against the provided context and simulated verification; untrusted-content flags (Day 14)
- [ ] 3.5 [docs] Verify: demo of valid, incomplete and inconsistent documents, and an embedded-instruction PDF (Day 15; log and screenshot)

## 4. Days 16-20: Hardening and hand-off

- [ ] 4.1 [api] Timeouts, bounded retries and the AI-unavailable path end to end
- [ ] 4.2 [docs] Hand-off to T4: evidence paths, document results and the claim-received event, signed by T4
- [ ] 4.3 [docs] Verify: document-to-receipt demo with T4's queue populated (Day 20; demo)
