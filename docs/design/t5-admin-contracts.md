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
    "updatedAt": "2026-12-16T00:00:00+00:00"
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

`info_request.reminder_day` must stay below `info_request.max_days`. The API does not check this yet.

## 2. Event endpoint

POST /api/admin/events

```json
{
  "type": "claim.received",
  "claimId": "6f1c2b9e-0000-4000-8000-000000000001"
}
```

Answer: 202 Accepted

```json
{
  "eventId": "a3d1c2e4-0000-4000-8000-000000000002",
  "type": "claim.received",
  "claimId": "6f1c2b9e-0000-4000-8000-000000000001"
}
```

An empty `type` gives 400.

### Event types

We use the names from T4's contract (`t4-personnel-contracts.md`, section 5).

| Type | Sent by |
|---|---|
| claim.received | T3 |
| component.routed | T4 |
| claim.status_changed | T4 |
| claim.documents_requested | T4 |
| claim.closed | T4 |

## 3. Open questions

- T4's example event uses `eventType` and `claimReference`. Our stub uses `type` and `claimId`. We need to agree one set of field names with T4.
- Should the endpoint check the type against the list above? Not yet.
- Departments, categories and routing rules are in `docs/product/assumed-business-rules.md`. They are not repeated here.
- Only administrators may call these endpoints. There is no sign-in yet.
