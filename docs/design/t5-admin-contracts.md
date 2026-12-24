# T5 Admin Contracts

Issue: #101
Owner: T5
Status: Draft

This document describes the settings API and the event endpoint.
Both work today. The event endpoint saves events and fills the customer inbox.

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
  "eventId": "a3d1c2e4-0000-4000-8000-000000000002",
  "type": "claim.received",
  "claimId": "6f1c2b9e-0000-4000-8000-000000000001"
}
```

The endpoint works in Development only until there is a sign-in. The sender picks `eventId`. The answer repeats the request.

| Result | When |
|---|---|
| 202 | Saved. The customer gets a notification (not for `component.routed`) |
| 200 | This `eventId` was already received. Nothing changes |
| 400 | Unknown `type` or missing `eventId` |
| 404 | The claim does not exist |

### Inbox

GET /api/notifications (signed-in customer, own messages only, newest first)

```json
[
  {
    "id": "0b8f7c7a-0000-4000-8000-000000000003",
    "eventId": "a3d1c2e4-0000-4000-8000-000000000002",
    "claimId": "6f1c2b9e-0000-4000-8000-000000000001",
    "recipientId": "customer:10000000-0000-0000-0000-000000000001",
    "title": "Claim received",
    "body": "We received your claim. This is not an approval.",
    "createdAt": "2026-12-23T09:00:00+00:00"
  }
]
```

### Event types

We use the names from T4's contract (`t4-personnel-contracts.md`, section 5).

| Type | Sent by |
|---|---|
| claim.received | T3 |
| component.routed | T4 |
| claim.status_changed | T4 |
| claim.documents_requested | T4 |
| claim.closed | T4 |

## 3. Categories, checklist and routing

| Method and path | What it does |
|---|---|
| GET, POST /api/admin/categories | List or add claim categories |
| PUT /api/admin/categories/{code} | Rename or switch off a category |
| GET /api/admin/document-rules | List the documents each category needs |
| PUT /api/admin/document-rules/{category}/{documentType} | Add or change one rule |
| GET /api/admin/routing-rules | List which department gets each category or flag |
| PUT /api/admin/routing-rules/{code} | Change the department |

```json
{ "categoryCode": "own_vehicle_damage", "documentTypeCode": "police_report",
  "minFiles": 1, "maxFiles": 1, "alternative": "incident_report" }
```

T3's checklist still reads its list from code. Moving it to these rules is a follow-up with T3.

## 4. Open questions

- T4's example event uses `eventType` and `claimReference`. We use `type` and `claimId`. We need to agree one set of field names with T4.
- Departments, categories and routing rules are in `docs/product/assumed-business-rules.md`. They are not repeated here.
- Only administrators may call these endpoints. There is no sign-in yet.

## 5. Metrics

GET /api/admin/metrics?from=2026-12-01&to=2026-12-31&department=vehicle_assessment&category=windscreen

All four filters are optional. Dates are Oman dates of submission. `from` after `to` gives 400.

```json
{
  "openClaims": 1,
  "byCategory": { "windscreen": 1 },
  "byDepartment": { "vehicle_assessment": 1 },
  "byAge": { "0-2 days": 1, "3-7 days": 0, "8-14 days": 0, "over 14 days": 0 },
  "byDay": { "2026-12-23": 1 },
  "bySupervisor": [{ "id": "7f0c2c1e-0000-0000-0000-000000000001", "name": "Sara", "openClaims": 1 }]
}
```

Drafts are not counted. Nothing closes a claim yet, so every submitted claim is open.
Awaiting information and escalations wait for T4's claim statuses.
A claim with several categories counts once in each, and once per department.

Acceptance criteria:
- Counts come from submitted claims only, calculated in C#, so the same data gives the same numbers.
- Open claims are shown by category, department, age, day submitted and supervisor.
- Filtering by date, department or category changes every number.
- A `from` date after the `to` date is refused with 400.

Sample input: `GET /api/admin/metrics?category=theft`, with one windscreen claim and one theft claim submitted.

Sample output:
```json
{
  "openClaims": 1,
  "byCategory": { "theft": 1 },
  "byDepartment": { "special_investigation": 1 },
  "byAge": { "0-2 days": 0, "3-7 days": 1, "8-14 days": 0, "over 14 days": 0 },
  "byDay": { "2026-12-18": 1 },
  "bySupervisor": [{ "id": "aaaaaaaa-0000-0000-0000-000000000002", "name": "Sara", "openClaims": 1 }]
}
```
