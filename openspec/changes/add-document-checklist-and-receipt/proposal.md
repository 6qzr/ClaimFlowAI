# Proposal

## Why

Once the customer confirms their claim components (T2), they need one combined list of the documents to upload, clear feedback on each file, and a durable claim reference that tells them the claim was received, not approved. T4's supervisor queue and T5's notifications start from that receipt. The sprint plan asks for the checklist and receipt contracts by Day 5.

**Owner:** T3 (document intelligence, completeness and claim receipt). T3 is away in Week 1, so T2 drafted this change as Week 1 architecture coordinator, for T3 to review and own on return. **Counterparts:** T2 (confirmed components, the claim in Documents pending), T4 (received claims and evidence), T5 (document rules, upload settings, the claim-received event), T1 (session scope and registry lookups).

## What Changes

- A **combined checklist** is computed from the confirmed components and T5's document rules. A document shared by several components is asked for once.
- **Secure uploads** of PDF, JPEG and PNG within the configured limits. Each file is stored privately and keeps its version, type, size and upload time. Customers only reach their own claims' files.
- **Replacement** keeps earlier versions and makes the new file the current one.
- **Document analysis** by the AI service: the document type, extracted fields with source page, read quality, uncertainty and flags. The API turns this into exactly one status per document (BR-DOC-03) with a plain reason. It never claims a document is authentic.
- **Manual path:** if AI or verification is unavailable, the upload is kept and the document waits for manual verification.
- **Submission** checks the checklist, accepts an explicit supervisor-review exception when mandatory documents are missing (BR-DOC-04), issues the reference `AMN-YYYY-NNNNNN` (BR-WF-01), moves the claim to Received and publishes `claim.received`. A retried submit returns the same reference.

## Capabilities

### New Capabilities
- `document-checklist`: combined checklist, uploads, file limits, versions and replacement, file access.
- `document-intelligence`: AI analysis, document statuses and reasons, consistency flags, untrusted content, AI failure.
- `claim-submission`: completeness check, supervisor-review exception, reference, acknowledgement, the Received transition and the claim-received event.

### Modified Capabilities
None. This change uses `claim-lifecycle`, `platform-operations` and `access-roles` from `add-platform-foundation` as they are.

## Contracts

| Contract | Publisher | Consumers |
|---|---|---|
| Checklist and document results, file content for authorized roles (`/api/documents`) | T3 | Customer UI, T4 |
| Submission and acknowledgement (`POST /api/documents/claims/{id}/submit`) | T3 | Customer UI |
| `claim.received` event: claim ID, reference, reporter, exception flag | T3 | T4, T5 |
| Document AI: analyze one file (`/api/document-ai`) | T3 (Python) | T3 (C#) only |
| Confirmed components and the claim in Documents pending | T2 | T3 (consumed) |
| Document rules and upload settings | T5 | T3 (consumed) |
| Session scope; vehicle registry lookup | T1 | T3 (consumed) |

It consumes BR-DOC-01 to BR-DOC-04 and BR-WF-01.

## Out of Scope

- The incident draft and components (T2), routing and decisions (T4), notification delivery (T5).
- Conclusive authentication of documents, fraud decisions and coverage decisions.
- Defining the "Other / uncertain" checklist: that is the supervisor's (open question 3).

## Impact

- **Code:** the Documents module in `src/api`, the `document_ai` package in `src/ai`, and the T3 chat step for checklist, upload and submission in `src/web`.
- **Data:** five tables in the `documents` schema (EF Core) and analysis metadata in the AI schema (Alembic). Files live in private storage behind an `IDocumentStorage` abstraction, never in the database.
- **Shared:** the claim reference is a unique column on `business.claim`, requested for foundation task 2.4 (needs T2, T3 and T4 approval).
