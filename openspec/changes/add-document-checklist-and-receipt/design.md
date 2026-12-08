# Design

## Context

T3 sits between T2 (the claim leaves Draft with confirmed components, in Documents pending) and T4 (the received claim enters a supervisor's queue). The customer stays in the shared chat frame (foundation D8): T3's chat step shows the checklist, takes uploads and submits. T3 is away in Week 1; T2 drafted this design from the assignment and the business rules, and every decision below is for T3 to confirm on return.

## Goals / Non-Goals

**Goals:** one checklist per claim, uploads that are never lost, a clear status and reason per document, a manual path whenever AI or verification fails, and a reference that is issued exactly once.

**Non-Goals:** authenticity or fraud decisions, coverage decisions, the "Other / uncertain" checklist (supervisor), and notification delivery (T5).

## Decisions

**D1: A document is one file slot; versions are its files.** `claim_document` is one uploaded document of a type (a claim may have several damage photographs). Each upload or replacement adds a `document_file` version, and the document points at its current one. A checklist item is satisfied when it has at least its minimum number of documents not in needs replacement.

**D2: Files live behind `IDocumentStorage`.** The first implementation writes to a private Docker volume under a generated key, never the customer's file name. The type is checked from the file's leading bytes, and a SHA-256 checksum is stored. Moving to object storage later changes only the implementation.

**D3: The API decides the status; the AI only reports.** After upload, the status is manual verification pending ("Waiting for the automatic check"). A background worker sends the file and the claim's authorized context (reporter name, plate, incident date) to the AI service and maps the result. Unreadable or wrong type gives needs replacement. A missing required field gives missing information. A contradiction, a suspicious-content flag, or AI or verification unavailable gives manual verification pending. Otherwise the status is accepted for intake. The mapping is a small table in the API, testable without AI.

**D4: The AI service gets the file, never the database.** `POST /api/document-ai/analyze` receives the file bytes and the context in one request, with the API's service credential. All model calls use a vision-capable alias through LiteLLM, and the output is a Pydantic model. The AI service stores only run metadata (model, duration, outcome, checksum) in the AI schema, not the file.

**D5: Submission is one transaction.** Check completeness (or the exception), insert `claim_submission`, take the next value of `documents.claim_reference_seq` and format `AMN-<year in Asia/Muscat>-<6 digits>` into `business.claim.reference`, move Documents pending → Received through the shared transition policy (foundation D1) with its audit entry, and write `claim.received` to the outbox (foundation D4). `claim_submission`'s primary key on `claim_id` and the unique reference make a second submission impossible. A retry returns the stored reference, with or without an `Idempotency-Key` (foundation D3).

**D6: Evidence is served through the API, not signed URLs.** T4 receives API paths (`/api/documents/files/{id}/content`). Each request checks the role and claim scope, so access can't outlive a reassignment.

### Data ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `checklist_item` (claim_id, document_type, required_by, min_files, max_files, mandatory), unique (claim_id, document_type) | API | documents | T3 |
| `claim_document` (id, claim_id, document_type, current_version, status, reason, flags) | API | documents | T3 |
| `document_file` (id, document_id, version, storage_key, original_name, content_type, size_bytes, sha256, uploaded_by, uploaded_at), unique (document_id, version) | API | documents | T3 |
| `document_analysis` (file_id, detected_type, fields, read_quality, flags, ai_status, analysed_at) | API | documents | T3 |
| `claim_submission` (claim_id PK, exception_requested, exception_reason, submitted_by, submitted_at) | API | documents | T3 |
| `claim.reference` (unique), `claim`, `claim_component` | API | business | Shared (foundation task 2.4) |
| `document_ai_run` (id, file_checksum, model, duration_ms, outcome, created_at) | AI | AI schema | T3 (Alembic) |

Foreign keys to `business.claim` are safe because the shared context migrates first (foundation D9). Document type codes are T5's codes, stored without a foreign key to `admin`.

### Published contracts

| Contract | File | Mock until Day 20 |
|---|---|---|
| `GET /claims/{id}/checklist`, `POST /claims/{id}/documents` (multipart), `PUT /documents/{id}/file`, `GET /documents/{id}`, `GET /files/{id}/content`, under `/api/documents` | `contracts/openapi/documents.yaml` | Prism mock + `contracts/samples/documents/checklist.json` |
| `POST /api/documents/claims/{id}/submit` (`Idempotency-Key`) | `contracts/openapi/documents.yaml` | Same Prism mock + `contracts/samples/documents/submit.json` |
| `claim.received` event | `contracts/events/claim.received.schema.json` | `contracts/samples/events/claim.received.json` |
| `POST /api/document-ai/analyze` (internal, API only) | `contracts/openapi/document-ai.yaml` | A canned-result stub in `document_ai` until Day 11 |

Errors use the foundation problem format with codes `unsupported_file_type`, `file_too_large`, `too_many_files`, `documents_incomplete` and `ai_unavailable`.

### Sample input and output

`POST /api/documents/claims/{id}/submit` with `{ "exceptionRequested": false }`:

```json
{
  "claimId": "6f1c2b9e-0000-4000-8000-0000000000c1",
  "reference": "AMN-2026-000123",
  "status": "Received",
  "customerStatus": "In review",
  "acknowledgement": "We received your claim AMN-2026-000123. This is not an approval: a supervisor will review it.",
  "pendingVerification": ["police_report"]
}
```

### Consumed contracts

| Contract | Owner | Until it is real |
|---|---|---|
| Confirmed components and the claim in Documents pending | T2 | `contracts/samples/incidents/draft-summary.json` fixture |
| Document rules and upload settings | T5 | Seeded constants matching BR-DOC-01 and BR-DOC-02 |
| Session scope; vehicle registry lookup | T1 | Development token; the registry mock's sample responses |

### ASSUMED rules used

BR-DOC-01 to BR-DOC-04, BR-WF-01, BR-ID-05.

## Risks / Trade-offs

- **Background analysis adds a worker.** Accepted: uploads stay fast, and a lost job only leaves the document in manual verification pending.
- **A local volume is not shared storage.** Fine for one Compose host; `IDocumentStorage` keeps the switch small.
- **Allowing submission with documents in manual verification pending** moves work to supervisors. Accepted: the assignment requires a manual-review path.

## Open Questions

1. (PO) Windscreen needs "a damage photograph" (BR-DOC-01) but photographs need at least 2 (BR-DOC-02). Which applies? (also T5 #61, question 1)
2. (PO) Do rule changes affect claims already in Documents pending? (also T5 #61, question 4)
3. (PO, T4) "Other / uncertain" has a supervisor-defined checklist, but the supervisor sees the claim only after Received. Is it submitted with no checklist and completed through an information request?
4. (PO) How many files may each non-photo document have? (also T5 #61, question 2)
5. (PO) Does a mandatory document in needs replacement block submission unless the customer asks for an exception? This design assumes yes.
6. (T1) Which simulated service verifies police report references, and who owns it in `src/mocks/`?
7. (Team) Does the six-digit number restart each year?
8. (T3) Review and confirm D1 to D6 on return.
