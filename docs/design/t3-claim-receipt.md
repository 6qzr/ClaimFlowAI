# T3: Claim receipt, idempotency and status (#119)

Submitting turns a draft into a received claim and gives the customer a reference such as
`AMN-2026-000123` (BR-WF-01). From `Received` on, the claim belongs to T4's workflow.

## Endpoints

`POST /api/documents/claims/{claimId}/submission` submits the claim.
`GET /api/documents/claims/{claimId}/submission` returns the receipt again.

| Answer | When |
|---|---|
| `200` | The receipt, also when the claim was already submitted |
| `400` | `exception_reason_required`, or `unknown_category` when a component's category has no checklist rules |
| `401` | Not signed in |
| `404` | The claim doesn't exist, belongs to someone else or is an expired draft; for `GET`, also a claim that isn't submitted yet |
| `409` | `facts_missing` or `documents_missing`; `missing` lists them |

- **Idempotent without a key.** A claim is submitted once, so its id is the key of
  `claim_submissions`. A retry or a second click gets the first receipt, whatever its body says.
- **Reference.** The number comes from the PostgreSQL sequence `claim_reference_seq`, so two
  claims never share one. Numbers can be skipped, and they don't restart each year. The year is
  the year in Oman at submission.
- **Event.** Submitting sends one `claim.received` event, saved together with the claim, which puts
  "Claim received" in the customer's inbox. The event's id is the claim's id, so a repeat adds
  nothing. It carries only the claim's id; the reference and status are read from the claim.
- **Facts.** The incident date, location and description must be confirmed, with at least one
  component (BR-INC-06). `facts_missing` lists what isn't there yet, for example `components`.
- **Categories.** They are the claim's confirmed components, read from the database, never from
  the request, so a customer can't leave one out to skip its documents.
- **Missing documents.** The customer completes them, or sends `exceptionRequested` with a reason
  for the supervisor (BR-DOC-04). If nothing is missing, no exception is recorded.

## Acceptance scenarios

- **WHEN** the facts and documents are complete **THEN** the claim is `Received` with a reference.
- **WHEN** the same claim is submitted again, even at the same moment **THEN** the reference is the same.
- **WHEN** a document is missing and no exception is requested **THEN** the answer is `409` and the claim stays a draft.
- **WHEN** a document is missing and an exception is requested with a reason **THEN** the claim is `Received`.
- **WHEN** another customer asks **THEN** the answer is `404`.

## Sample input and output

```json
{ "exceptionRequested": true, "exceptionReason": "The registration was in the stolen car" }
```

```json
{
  "reference": "AMN-2026-000123",
  "status": "Received",
  "submittedAt": "2026-12-23T05:18:34.140565+00:00",
  "exceptionRequested": true
}
```

## Open points

1. **Status history.** The ERD proposes that T3 creates `ClaimAuditEntry` here (open question 2),
   and T4's #120 also covers the audit trail. Not created until T3 and T4 agree who owns it.
2. **Documents after submission.** They can still be uploaded and replaced, because a supervisor
   may ask for more. Should that be allowed only while information is requested?
