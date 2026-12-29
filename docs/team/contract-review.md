# Contract review before the Day 20 freeze (#200)

Reviewer: T5 (architecture). Checked against `main` at 46a0599 on 29 Dec.
Method: every controller route compared with the docs, then the request and response shapes,
statuses and events read in the code. Nothing was run against a live server.

## Fix before the freeze

| Owner | Gap |
|---|---|
| T2 | CI is red on `main`: the Contracts job fails because `POST /api/incidents/drafts/{id}/component-suggestions` is in no contract doc (#189). |
| T3 | `claim.received` is never sent. Submitting a claim does not call `EventService`, so the customer gets no "claim received" message (#207). |
| T3 | The checklist and upload endpoints have no contract: `GET .../checklist`, `POST .../documents`, `POST /api/documents/{documentId}/files`. |
| T3, T5 | Document rules changed in admin have no effect: the checklist still reads `DocumentRules.ByCategory` in code. |
| T4 | `t4-personnel-contracts.md` section 4 shows `action: "Forward"` on `POST /api/personnel/components/{id}/transitions`. The code answers 400: it accepts `Approve`, `Reject`, `CloseComponent`, `RequestInformation`, `InformationReceived`. |
| T4 | Four endpoints have no contract: staff login, claim details, supervisor transitions, department claim details. |
| T5, lead | Settings, departments, rules and metrics endpoints need no sign-in. Anyone who reaches the API can change the rules (#204). |

## Smaller gaps

| Owner | Gap |
|---|---|
| T4 | Section 5 shows events with `eventType` and `claimReference`. The code uses `eventId`, `type`, `claimId`. |
| T4 | The transition response also has `claimId`, `componentId`, `claimReference` and `action`; the doc lists three fields. |
| T4 | `t4-personnel-claim-details.md` and `t4-supervisor-transitions.md` describe the demo endpoints only, not the real ones. |
| T4 (T1's doc) | The policy-version sample leaves out the `status` field. |
| T5 | `t5-data-models.md` and `erd.md` show a delivery log and notification status that are not built (#202). |

## Fixed in this change (T5's own)

- Departments and staff users now have a contract; their six lines are gone from `KNOWN_GAPS`.
- The dashboard counted Resolved and Closed claims as open. It no longer does.
- Out-of-date notes in the admin contract corrected.

## Matches the code

Incident draft (except the suggestion endpoint), claim receipt, intake readiness, identity and
policy routes, the AI service's `/suggest-components`, and the chat step ids.
