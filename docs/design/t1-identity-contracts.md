# T1 Identity Contracts: Sign-in, Session and Policy API

Owner: T1
Issue: #97
Consumers: T2 (who the reporter is, the policy version on the incident date), T4 (policy lookups), the web app (sign-in screens)

These are the Sprint 1 contracts for sign-in and policy retrieval. Everything here is
synthetic data. The ids and numbers in the samples come from the seed (`Data/IdentitySeed.cs`),
so you can try them as soon as the endpoints exist.

## 1. Rules the endpoints follow

| Rule | What the API does |
|---|---|
| BR-ID-01 | Option A: mobile + licence number. The session sees **all** of that customer's policies and vehicles. |
| BR-ID-02 | Option B: policy number only. The session sees **only that one policy**. The OTP goes to the policyholder's mobile (the company's mobile for a company policy). |
| BR-ID-03 | OTP: 6 digits, valid 5 minutes, 3 attempts. 3 codes for the same identifier in 15 minutes → 15-minute lockout. A wrong mobile, licence or policy number gets the **same** message as any other failure, so the API never reveals who is a customer. |
| BR-ID-04 | A session expires after 30 minutes without activity. Every request resets the 30 minutes. |
| BR-ID-05 | Expired licence, expired registration or a registry mismatch: flag it and continue. Registry down: verification `pending`, continue. |
| BR-ID-07 | An authorised driver who is not the policyholder sees nothing of that policy with Option A; to report on it, they use Option B (policy number). |
| The customer comes from the server | After sign-in, the API reads who the customer is from the token. No endpoint accepts a customer id in the body or the URL. |
| Out of scope = not found | A policy or vehicle outside the session's scope returns `404`, the same as one that does not exist. |

## 2. Endpoints

Base path: `/api/identity`. JSON, camelCase field names, string enum values. Errors use problem
details (`application/problem+json`), like T2's contract. Every endpoint except the two
`verification` ones needs the token: `Authorization: Bearer <token>`.

| Method and path | Purpose | Success | Errors |
|---|---|---|---|
| `POST /verification/start` | Start sign-in (Option A or B) and send the OTP | `200` challenge | `400` generic, `429` lockout |
| `POST /verification/confirm` | Check the OTP and create the session | `200` token | `400` generic |
| `GET /session` | The signed-in customer's session | `200` | `401` |
| `GET /vehicles` | Vehicles this session may see, each with `relationship`: owner, policyholder, or insured | `200` list | `401` |
| `GET /policies` | Policies this session may see | `200` list | `401` |
| `GET /policies/{policyId}` | One policy with its current version | `200` | `401`, `404` |
| `GET /policies/{policyId}/version?date=YYYY-MM-DD` | The version active on a date (the incident date) | `200` | `400` bad date, `401`, `404` |
| `GET /policies/{policyId}/versions` | The policy history: every version, oldest first | `200` list | `401`, `404` |
| `GET /policies/{policyId}/drivers?date=YYYY-MM-DD` | Who may be chosen as the driver (policyholder and authorised drivers); the date is optional | `200` list | `401`, `404` |

## 3. Sample payloads

### Start sign-in, Option A (Ahmed)

`POST /api/identity/verification/start`

```json
{ "method": "A", "mobile": "+96891000001", "licenceNumber": "LIC-1001" }
```

Response `200`. The mobile is masked; the code is not in the response.

```json
{
  "challengeId": "8b0c6d2a-0000-4000-8000-0000000000a1",
  "maskedMobile": "****0001",
  "expiresAt": "2026-12-20T10:05:00+04:00"
}
```

### Start sign-in, Option B (company policy)

```json
{ "method": "B", "policyNumber": "AMN-POL-0004" }
```

Response `200`: same shape. The code goes to Oman Logistics LLC's mobile (`****0001`).

### Any failure (wrong details, wrong code, expired code)

Response `400`, always the same text:

```json
{ "title": "We couldn't verify those details", "status": 400 }
```

After 3 codes for the same identifier in 15 minutes, `start` returns `429`:

```json
{ "title": "Too many attempts. Please try again in 15 minutes.", "status": 429 }
```

### Confirm the code

`POST /api/identity/verification/confirm`

```json
{ "challengeId": "8b0c6d2a-0000-4000-8000-0000000000a1", "code": "482913" }
```

Response `200`:

```json
{
  "token": "<token>",
  "role": "customer-full",
  "expiresAt": "2026-12-20T10:30:00+04:00"
}
```

### The session

`GET /api/identity/session` (Salim, expired licence):

```json
{
  "role": "customer-full",
  "verificationStatus": "flagged",
  "flags": ["expired licence", "expired registration"],
  "expiresAt": "2026-12-20T10:30:00+04:00"
}
```

### Policies

`GET /api/identity/policies` (Ahmed, Option A: both of his policies):

```json
[
  { "id": "40000000-0000-0000-0000-000000000001", "policyNumber": "AMN-POL-0001", "productCode": "comprehensive", "status": "active" },
  { "id": "40000000-0000-0000-0000-000000000005", "policyNumber": "AMN-POL-0005", "productCode": "basic", "status": "lapsed" }
]
```

With Option B the list has exactly one policy.

### Policy version on the incident date (for T2)

`GET /api/identity/policies/40000000-0000-0000-0000-000000000001/version?date=2026-08-15`

The incident was in August, so the answer is version 1 (standard), not today's comprehensive version:

```json
{
  "policyId": "40000000-0000-0000-0000-000000000001",
  "versionId": "50000000-0000-0000-0000-000000000001",
  "versionNumber": 1,
  "productCode": "standard",
  "startDate": "2026-07-01",
  "endDate": "2026-09-30",
  "vehicleId": "30000000-0000-0000-0000-000000000001",
  "insuredValue": 9500.000,
  "flag": null
}
```

No version covers the date (BR-POL-03): still `200`, with a flag, so the claim continues for human review.

```json
{ "policyId": "40000000-0000-0000-0000-000000000001", "versionId": null, "flag": "no active policy on incident date" }
```

## 4. What other modules get from the session

Other modules do not call `/session`. They ask for the current session in code, the same way
T2 and T3 use `ICurrentCustomer`, which is backed by the real session: `[SignedIn]` on a
controller reads the token (`401` without one) and hands the session to `SessionCustomer`.

```csharp
public interface ICurrentSession
{
    string Role { get; }          // "customer-full" or "customer-policy-only"
    Guid? CustomerId { get; }     // filled for Option A
    Guid? PolicyId { get; }       // filled for Option B
}
```

Exactly one of `CustomerId` and `PolicyId` is filled.

**Answer to T2's open question 2 (#135):** the reporter is `CustomerId` for an Option A session
and `PolicyId` for an Option B session, always taken from the session, never from the request.

## 5. Seed examples to test with

| Case | Sign in with | Expect |
|---|---|---|
| Normal, two vehicles | A: `+96891000001` + `LIC-1001` (Ahmed) | 2 vehicles, 2 policies; AMN-POL-0001 has 2 versions |
| Expired licence and registration | A: `+96891000002` + `LIC-1002` (Salim) | Signs in; `verificationStatus: flagged` |
| Company policy, policy number only | B: `AMN-POL-0004` | Only that policy; drivers Fatma and Khalid |
| Lapsed policy | Ahmed's AMN-POL-0005 | `status: lapsed` |
| Registry discrepancy | A: `+96891000005` + `LIC-1005` (Maryam) | Signs in; `verificationStatus: flagged`, `registry discrepancy` |
| Registry down | A: `+96891000004` + `LIC-1004` (Khalid) | Signs in; `verificationStatus: pending`, `registry unavailable` |
| Authorised driver | A: `+96891000003` + `LIC-1003` (Fatma) | Sees no policies or vehicles (BR-ID-07); to report for the Hilux she uses B: `AMN-POL-0004` |
| Wrong details | A: `+96891000001` + `LIC-9999` | `400` generic message |

## 6. Open questions

1. (T4) Staff have no customer session. Does the copilot need a staff policy lookup, or does it read policies through T4's own module?
2. (Team) Where does the customer see the simulated OTP in development: in the chat, or in the API log?
