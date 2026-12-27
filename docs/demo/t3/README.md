# T3 demo: documents, sending and receipt (#124)

The files and the customer are made up. Start the app as in the main README and choose "Report an
incident". Sign in with mobile `+96891000001` and licence `LIC-1001`; the code is in the API
terminal. Choose the component **Theft**: it needs a police report and a vehicle registration.

## 1. Complete claim

| Do this | The chat answers |
|---|---|
| Choose "Police report", attach `police-report.pdf` | Received; vehicle registration still needed |
| Choose "Vehicle registration", attach `vehicle-registration-blurry.pdf` | The image is blurry; upload a clearer one |
| Attach `vehicle-registration.pdf` | You have added every document we need |
| "Send my claim", then "Yes, send it" | A reference such as `AMN-2026-000123`, status `Received` |

## 2. A document is missing (BR-DOC-04)

| Do this | The chat answers |
|---|---|
| Start another theft report and add only `police-report.pdf` | Vehicle registration still needed |
| "Send my claim" | What is missing, and asks why |
| Write "It was in the stolen car", then "Yes, send it" | A reference, and a supervisor will look at the reason |

## Acceptance criteria

- **WHEN** nothing is missing **THEN** the customer confirms once and gets the receipt.
- **WHEN** documents are missing **THEN** the claim is sent only with a reason.
- **WHEN** the customer chooses "Go back" **THEN** nothing is sent.
- **WHEN** the API is down **THEN** the message is marked "Not sent", and "Try again" never
  creates a second claim.

The check reads only the file name (`docs/design/t3-intake-readiness.md`); the real one comes in
Sprint 2.
