# T5 Admin Contracts

Issue: #101
Owner: T5
Status: Draft

This document describes the settings API and the event endpoint.
Both work today. The event endpoint is a stub and saves nothing yet.

## 1. Settings API

### List settings

GET /api/admin/settings

```json
[
  {
    "key": "upload.max_file_mb",
    "value": "10",
    "updatedAt": "2026-12-16T07:00:00+00:00"
  }
]
```

### Change a setting

PUT /api/admin/settings/{key}

```json
{ "value": "20" }
```

| Result | When |
|---|---|
| 200 | Saved. The body is the updated setting |
| 400 | The value is not allowed for this key |
| 404 | The key does not exist. We never create new keys |

### Settings we start with

| Key | Start value | Allowed values |
|---|---|---|
| escalation.unassigned_working_days | 1 | whole number above 0 |
| escalation.review_working_days | 2 | whole number above 0 |
| info_request.max_days | 14 | whole number above 0 |
| info_request.reminder_day | 7 | whole number above 0 |
| notification.max_retries | 3 | whole number above 0 |
| upload.max_file_mb | 10 | whole number above 0 |
| upload.max_files_per_claim | 25 | whole number above 0 |
| upload.allowed_types | pdf,jpeg,png | any of pdf, jpeg, png, separated by commas |
| calendar.working_days | sun,mon,tue,wed,thu | any of sun to sat, separated by commas |
| classification.min_confidence | 0.6 | number from 0 to 1 |

Values are always text. The reader turns them into numbers.

## 2. Event endpoint

POST /api/admin/events

```json
{
  "type": "claim.submitted",
  "claimId": "6f1c2b9e-0000-4000-8000-000000000001"
}
```

Answer: 202 Accepted

```json
{
  "eventId": "a3d1c2e4-0000-4000-8000-000000000002",
  "type": "claim.submitted",
  "claimId": "6f1c2b9e-0000-4000-8000-000000000001"
}
```

An empty `type` gives 400.

### Event types (proposed)

| Type | When | Sent by |
|---|---|---|
| claim.submitted | The customer submits a claim | T3 |
| claim.info_requested | Staff ask the customer for more information | T4 |
| claim.decided | A department approves or rejects a component | T4 |

## 3. Open questions

- Who confirms the final list of event types? Needs the product owner, T3 and T4.
- Should the endpoint check the type against the list above? Not yet, the list may change.
- Departments, categories and routing rules are in `docs/product/assumed-business-rules.md`. They are not repeated here.
- Only administrators may call these endpoints. There is no sign-in yet.
