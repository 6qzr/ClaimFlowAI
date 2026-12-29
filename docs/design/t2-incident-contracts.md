# T2 Incident Contracts: Draft API and Sample Payloads

Owner: T2
Issue: #98
Consumers: T1 (who the reporter is), T3 and T4 (read the draft summary)

These are the Sprint 1 endpoints of the incident draft. They run without the AI service: the
customer types the facts, and the AI only suggests facts in Sprint 2. Everything here is
synthetic data.

## 1. Rules the endpoints follow

| Rule | What the API does |
|---|---|
| The reporter comes from the server | The API reads the reporter from T1's signed-in session (`Authorization: Bearer <token>`), never from the request body: `customer:{customerId}` after Option A, `policy:{policyId}` after Option B. No valid session is `401`. |
| The draft's policy | After Option B the draft starts with the session's one policy. After Option A `policyId` is `null` until the customer says which car it was; the API then picks the policy covering that car on the incident date. |
| The draft's car | `vehicleId` is `null` until the customer says which car it was, after the date. The chat doesn't ask when the customer may see only one car; it says which car it used. Only cars from T1's `GET /api/identity/vehicles` are accepted. |
| A customer never sees another customer's draft | A draft that belongs to someone else returns `404`, the same as a draft that does not exist, so its existence is not revealed. |
| BR-INC-01 | Every write updates `lastActivityAt`. |
| BR-INC-03 | A new draft starts with `incident_date`, `location` and `description` in state `Unknown` with no value. |
| BR-INC-05 | A possible duplicate is one of the customer's **own** open claims (a draft that hasn't expired, or a sent claim not yet Resolved or Closed) on the same car with an incident date within 2 days. A claim with no policy yet counts as the same car. Claims by anyone else are never listed. The web app shows an alert and lets the customer carry on. The "semantically similar description" part waits for the AI work. |
| BR-COV-02, BR-COV-06 | Every category is offered. Once components are chosen, the API says which ones the product in force on the incident date may not cover; the web app warns once and the customer can still send them. "Other / uncertain" is never listed (BR-COV-03). With no policy, no date or no version that day, nothing is listed. The table lives in `Services/CoverageTable.cs` until a shared coverage table exists. |
| BR-INC-08 | After the customer describes what happened, the AI may suggest categories. The API reads the description from the draft (never from the request), sends it with T5's switched-on categories to the AI service, keeps only codes it offered, and drops anything below T5's `classification.min_confidence` setting (0.6), read on every call. At most 3 come back, strongest first. "Other / uncertain" is never suggested: it stays at the end of the normal list. Nothing is added to the draft until the customer taps it. If the AI is down, slow or gives an unusable answer, the customer gets the normal list and no error. |
| BR-INC-06 | Those three facts are the ones the customer needs before leaving the draft (components come in Sprint 2). |

## 2. Endpoints

Base path: `/api/incidents`. Requests and responses are JSON; field names are camelCase and
enum values are strings. Errors use the standard problem details format (`application/problem+json`).

| Method and path | Purpose | Success | Errors |
|---|---|---|---|
| `POST /drafts` | Start a new draft for the signed-in customer | `201` with the draft, `Location` header | `401` |
| `GET /drafts` | List the customer's open drafts, most recently active first | `200` with a list (empty if none) | `401` |
| `GET /drafts/{id}` | Resume a draft: facts and conversation | `200` with the draft | `401`, `404` |
| `POST /drafts/{id}/messages` | Save one customer message | `201` with the draft | `400` empty text, `401`, `404` |
| `PUT /drafts/{id}/facts/{name}` | Customer types or clears one fact | `200` with the draft | `400` unknown fact name, or an `incident_date` that isn't `YYYY-MM-DD` or is after today in Muscat (BR-INC-09), `401`, `404` |
| `PUT /drafts/{id}/vehicle` | Which car it was, body `{ "vehicleId": "..." }`; after Option A also sets the policy and recomputes `policyFlag` | `200` with the draft | `401`, `404` draft or car not the customer's |
| `PUT /drafts/{id}/policy` | Choose the draft's policy, body `{ "policyId": "..." }` | `200` with the draft | `401`, `404` draft or policy not the customer's |
| `PUT /drafts/{id}/components` | What was damaged, body `{ "categoryCodes": ["windscreen", "theft"] }`; replaces the previous list | `200` with the draft | `400` empty list or unknown category, `401`, `404` |
| `POST /drafts/{id}/component-suggestions` | Ask the AI which categories fit the description (BR-INC-08); saves what it suggested | `200` with `{ "available", "suggestions": [{ "code", "name", "confidence" }] }`; `available` is `false` when the AI couldn't answer | `401`, `404`, `409` no description yet |
| `GET /drafts/{id}/possible-duplicates` | The customer's own open claims that may be the same incident (BR-INC-05) | `200` with a list (empty if none, or while the date is unknown) | `401`, `404` |
| `GET /drafts/{id}/coverage` | The chosen components the policy on the incident date may not cover | `200` with `{ "productCode", "notCovered": [codes] }`; `productCode` is `null` when unknown | `401`, `404` |
| `GET /api/incidents/categories` | The categories a customer can choose: T5's switched-on ones, "Other / uncertain" last | `200` with `[{ "code", "name" }]` | `401` |

Every endpoint except the list returns the whole draft, so the web app never has to merge partial
updates. The list returns a short summary per draft; the web app then loads the one the customer picks.

A draft with no activity for 30 days has expired (BR-INC-01): it is left out of the list, and the
other endpoints answer `404` for it, as if it were already deleted.

## 3. Sample payloads

### Start a draft

`POST /api/incidents/drafts` with no body.

```json
{
  "id": "6f1c2b9e-0000-4000-8000-0000000000c1",
  "status": "Draft",
  "policyId": null,
  "policyFlag": null,
  "vehicleId": null,
  "components": [],
  "createdAt": "2026-12-16T09:15:00+04:00",
  "lastActivityAt": "2026-12-16T09:15:00+04:00",
  "facts": [
    { "name": "incident_date", "value": null, "state": "Unknown", "source": "Customer", "sourceText": null },
    { "name": "location", "value": null, "state": "Unknown", "source": "Customer", "sourceText": null },
    { "name": "description", "value": null, "state": "Unknown", "source": "Customer", "sourceText": null }
  ],
  "messages": []
}
```

### Save a message

`POST /api/incidents/drafts/6f1c2b9e-0000-4000-8000-0000000000c1/messages`

```json
{ "text": "A car hit mine while it was parked at City Centre Muscat" }
```

Response `201`: the draft, with the message added. The server sets `seq` and `createdAt`.

```json
{
  "id": "6f1c2b9e-0000-4000-8000-0000000000c1",
  "status": "Draft",
  "lastActivityAt": "2026-12-16T09:16:10+04:00",
  "facts": [ "...unchanged..." ],
  "messages": [
    { "seq": 1, "author": "Customer", "text": "A car hit mine while it was parked at City Centre Muscat", "createdAt": "2026-12-16T09:16:10+04:00" }
  ]
}
```

### Type a fact

`PUT /api/incidents/drafts/6f1c2b9e-0000-4000-8000-0000000000c1/facts/location`

```json
{ "value": "City Centre Muscat, car park level 1" }
```

Response `200`: the fact is now `{ "name": "location", "value": "City Centre Muscat, car park level 1", "state": "Confirmed", "source": "Customer", "sourceText": null }`.
A value the customer typed is `Confirmed`. Sending `{ "value": null }` sets the fact back to `Unknown`.

### List open drafts

`GET /api/incidents/drafts`

```json
[
  {
    "id": "6f1c2b9e-0000-4000-8000-0000000000c1",
    "policyId": "40000000-0000-0000-0000-000000000001",
    "createdAt": "2026-12-16T09:15:00+04:00",
    "lastActivityAt": "2026-12-16T09:20:00+04:00",
    "description": "A car hit mine while it was parked"
  }
]
```

`description` is `null` until the customer gives one. A customer with no open drafts gets `[]`.

### Possible duplicates

`GET /api/incidents/drafts/{id}/possible-duplicates`. `reference` is `null` while the other claim is a draft.

```json
[
  {
    "id": "6f1c2b9e-0000-4000-8000-0000000000c2",
    "status": "Received",
    "reference": "AMN-2026-000001",
    "incidentDate": "2026-12-20",
    "description": "A car hit my rear bumper"
  }
]
```

### Coverage

`GET /api/incidents/drafts/{id}/coverage` for a Basic policy with Theft and Third-party damage chosen.

```json
{ "productCode": "basic", "notCovered": ["theft"] }
```

### Component suggestions (BR-INC-08)

`POST /api/incidents/drafts/{id}/component-suggestions` with no body, after the description
"Someone reversed into me in a car park and cracked the windscreen".

```json
{
  "available": true,
  "suggestions": [
    { "code": "windscreen", "name": "Windscreen", "confidence": 0.92 },
    { "code": "own_vehicle_damage", "name": "Own vehicle damage", "confidence": 0.71 }
  ]
}
```

| Situation | Response | What the chat does |
|---|---|---|
| Suggestions at or above the setting | `200`, `available: true`, up to 3 suggestions | "It sounds like: Windscreen, Own vehicle damage. Is that right?" One tap adds each one; the full list stays below. |
| Nothing reaches the setting | `200`, `available: true`, `suggestions: []` | The normal list, with "Other / uncertain" at the end. |
| AI down, slower than 8 seconds, or an unusable answer | `200`, `available: false`, `suggestions: []` | The normal list, with no error and no mention of the AI. |
| The description is still unknown | `409` | Not called: the chat asks for the description first. |

The suggestion is advice. The components are only set by `PUT /drafts/{id}/components`, after the
customer taps them.

**What is saved.** Each answer is stored with the draft: the model alias, every allowed code with
its confidence (including those below the setting, to tune the threshold later), the threshold used
and the time. When the customer then sets the components, the API records which suggestions they
kept. Supervisors can later see the suggestion next to what the customer chose.

**What is sent to the AI.** Only the description and the category codes and names. No name,
mobile, licence, policy or car is sent.

**Asking again.** If the description hasn't changed since the last suggestion, the saved answer is
returned without asking the AI again. A new description asks again.

### Someone else's draft

`GET /api/incidents/drafts/{id of another customer's draft}`

```json
{ "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5", "title": "Not Found", "status": 404 }
```

## 4. Consumed contracts

| Contract | Owner | Until it is real |
|---|---|---|
| The signed-in session (`CurrentSession`) | T1 | Real since #151 |
| Which policies a session may see (`PolicyService`) | T1 | Real since #151 |
| The version in force on a date (`PolicyService.GetVersionOnDateAsync`) | T1 | Real since #153 |
| Which cars a session may see (`VehicleService`, `GET /api/identity/vehicles`) | T1 | Real |
| `POST /suggest-components` on the AI service (`docs/design/ai-service.md`) | T2 | Built in #210; the .NET call comes in #190 |
| The `classification.min_confidence` setting and the switched-on categories | T5 | Real |

### The policy on the incident date (BR-POL-02, BR-POL-03, BR-POL-05)

Whenever the incident date or the policy changes, the API asks T1 for the version in force on
that date and sets `policyFlag`:

| Version on the incident date | `policyFlag` |
|---|---|
| Active, or superseded (it was the version in force then) | `null` |
| None | `"no active policy on incident date"` |
| Lapsed or cancelled | `"policy lapsed on incident date"` |

A flag never blocks the customer: the chat tells them a person will check their cover. Until the
draft has both a confirmed date and a policy, `policyFlag` is `null` (nothing to check yet).
After Option A the draft gets its policy from the car the customer chose: the policy with that car
on the incident date, else the one that had it most recently, so the flag says it wasn't in force.
A car on none of the customer's policies is flagged `"no active policy on incident date"`. A new
date can mean another policy, so the policy is worked out again whenever the date changes.

## 5. Open questions

1. (PO) Besides the three facts in BR-INC-06, which facts should the draft ask for (other parties, police report, parked or moving)?
2. ~~(T1) Which claim from T1's session identifies the reporter?~~ Answered: the customer ID after Option A, the policy ID after Option B (see section 1).
3. (T3, T4) Is this draft shape enough for your read-only views, or do you need a smaller summary endpoint?
