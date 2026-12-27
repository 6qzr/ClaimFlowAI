# T3: Document checklist and upload in the chat (#94)

After the customer chooses what was damaged, the `documents` step lists the documents the claim
needs and takes the files one at a time. The results come from the mock check
(`t3-intake-readiness.md`) until Sprint 2.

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

- Sending the claim and showing the receipt (`t3-claim-receipt.md`).
- The 25 files per claim limit (BR-DOC-02). The chat stops at each line's maximum, but the API
  doesn't check either limit yet.
