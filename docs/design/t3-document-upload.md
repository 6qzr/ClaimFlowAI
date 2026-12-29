# T3: Document checklist and upload in the chat (#94)

After the customer chooses what was damaged, the `documents` step lists the documents the claim
needs and takes the files one at a time. The results come from the mock check
(`t3-intake-readiness.md`) until Sprint 2.

## Endpoints

All need the customer's session token. Errors are problem details; the code is in `detail`.

| Method and path | Purpose | Success |
|---|---|---|
| `GET /api/documents/claims/{claimId}/checklist?categories=theft,windscreen` | One combined checklist for the categories (BR-DOC-01) | `200` with the list; empty for only `other_uncertain` |
| `POST /api/documents/claims/{claimId}/documents` | Upload a new document: form fields `documentTypeCode` and `file` | `201` with the document |
| `POST /api/documents/{documentId}/files` | Upload the next version of a document: form field `file` | `200` with the document |

| Error | When |
|---|---|
| `400` | `unsupported_file_type`, `file_too_large` or `unknown_category`; also a missing field or category, or a request over 11 MB, which have no code |
| `401` | Not signed in |
| `404` | The claim or document doesn't exist or belongs to someone else |
| `409` | `replaced_at_the_same_time`: two replacements at once; send it again |

- **Status.** `AcceptedForIntake`, `NeedsReplacement` or `ManualVerificationPending`, always with a
  `reason` for the customer (BR-DOC-03). `MissingInformation` exists but nothing sets it yet.
- **Complete.** A line is complete when it has `minFiles` documents that don't need replacing.
- **Alternative.** Another document type that completes the same line, or `null`.
- **File type.** It is read from the file's content, not its name (BR-DOC-02).

A checklist line. Documents here have no `currentFile`:

```json
{
  "documentTypeCode": "police_report",
  "alternative": null,
  "minFiles": 1,
  "maxFiles": 1,
  "complete": true,
  "documents": [
    {
      "id": "01a2bd8d-1ddc-7ad3-a767-ff2fb1dd6a0e",
      "documentTypeCode": "police_report",
      "currentVersion": 2,
      "status": "AcceptedForIntake",
      "reason": "Readable and the right kind of document"
    }
  ]
}
```

The document that both uploads return:

```json
{
  "id": "01a2bd8d-1ddc-7ad3-a767-ff2fb1dd6a0e",
  "documentTypeCode": "police_report",
  "currentVersion": 2,
  "status": "AcceptedForIntake",
  "reason": "Readable and the right kind of document",
  "currentFile": {
    "version": 2,
    "originalName": "police-report.pdf",
    "contentType": "application/pdf",
    "sizeBytes": 48213,
    "uploadedAt": "2026-12-28T16:47:52.063075+00:00"
  }
}
```

## Acceptance scenarios

- **WHEN** the customer finishes the components **THEN** one checklist shows each document as
  needed, added or needs replacing, and a shared document appears once (BR-DOC-01).
- **WHEN** a file is accepted **THEN** the chat gives the result and shows what is left.
- **WHEN** a file needs replacing **THEN** the chat says why, and the next file becomes the next
  version of the same document.
- **WHEN** a file is over 10 MB or isn't a PDF, JPEG or PNG **THEN** the chat says so and nothing
  is saved (BR-DOC-02).
- **WHEN** the API is down **THEN** the file is marked "Not sent" with "Try again".
- **WHEN** the customer stops early and continues the report later **THEN** the files already
  added are still in the list.
- **WHEN** the claim is only "Other / uncertain" **THEN** no documents are asked for.

## Sample

For theft, with `police-report.pdf` attached:

```
Aman:     Police report: needed
          Vehicle registration: needed
Customer: Police report
Aman:     Attach this document: Police report. PDF, JPEG or PNG, up to 10 MB.
Customer: police-report.pdf
Aman:     Police report received. Readable and the right kind of document.
Aman:     Police report: added
          Vehicle registration: needed
```

To see the other results, put `blurry` or `unclear` in the file name.

## Not here yet

- The 25 files per claim limit (BR-DOC-02). The chat stops at each line's maximum, but the API
  doesn't check either limit yet.
- An unknown `documentTypeCode` is accepted and matches no checklist line. It should answer `400`.
- No endpoint opens the uploaded file, so staff can't see it yet.
