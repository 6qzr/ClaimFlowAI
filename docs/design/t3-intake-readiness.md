# T3: Intake readiness and mock AI status (#114)

Until the real AI check arrives in Sprint 2, `MockDocumentCheck` gives every uploaded or
replaced file one status with a plain reason (BR-DOC-03). It reads only the file name, so a demo
always gives the same answer:

| File name contains | Status | Reason |
|---|---|---|
| `blurry` | `NeedsReplacement` | The image is blurry; upload a clearer one |
| `unclear` | `ManualVerificationPending` | The check was not sure; a person will look at it |
| anything else | `AcceptedForIntake` | Readable and the right kind of document |

## Endpoint

`GET /api/documents/claims/{claimId}/readiness?categories=theft`

The claim is ready when every line of the combined checklist is complete. A file that needs
replacement does not count; one waiting for a person does, and is counted in
`pendingVerification`. If something is missing at submission, the customer completes it or asks
for a supervisor exception (BR-DOC-04, #119).

Open point: `other_uncertain` has no checklist until the supervisor defines one (BR-DOC-01), so a
claim with only that category shows `ready: true` for now.

| Answer | When |
|---|---|
| `200` | The readiness below |
| `400` | No category, or `unknown_category` |
| `404` | The claim doesn't exist or belongs to someone else |

## Acceptance scenarios

- **WHEN** a file named `blurry-report.jpg` is uploaded **THEN** it is `NeedsReplacement` with a reason.
- **WHEN** every checklist line has a usable file **THEN** `ready` is `true`.
- **WHEN** a line has no usable file **THEN** `ready` is `false` and the line is in `missing`.
- **WHEN** another customer asks **THEN** the answer is `404`.

## Sample input and output

Theft claim, with `blurry-report.jpg` uploaded as the police report and no registration yet:

```json
{
  "ready": false,
  "missing": ["police_report", "vehicle_registration"],
  "needsReplacement": ["police_report"],
  "pendingVerification": 0
}
```
