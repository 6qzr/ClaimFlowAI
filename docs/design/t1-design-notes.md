# T1 Design Notes: Identity, Vehicle and Policy Retrieval

Owner: T1 (@MohammedAlkahali)
Issue: #8
Consumers: T2 (verified context, policy by date), T3 (IDs), T4 (policy search)

## 1. Scenarios

| # | Scenario | Expected result | Rule |
|---|---|---|---|
| 1 | Option A: mobile + licence match, correct OTP | Full session: sees own vehicles, policies and claims | BR-ID-01 |
| 2 | Option A: mobile and licence belong to different people | No OTP sent; generic message "We couldn't verify those details" | BR-ID-03 |
| 3 | Customer enters a wrong OTP | Generic message; attempt counted; can try again | BR-ID-03 |
| 4 | Customer enters a wrong OTP 3 times | Generic message; code cancelled; must request a new code | BR-ID-03 |
| 5 | Customer enters the OTP after 5 minutes | Generic message; code expired; must request a new code | BR-ID-03 |
| 6 | Customer requests a 4th OTP within 15 minutes | Generic message; no code sent; locked for 15 minutes | BR-ID-03 |
| 7 | Option B: policy number, correct OTP | Policy-only session: sees that one policy and its claims only | BR-ID-02 |
| 8 | Option B session requests the profile or another vehicle | Denied: returns "not found"; no personal details revealed | BR-ID-02 |
| 9 | Customer is inactive for 30 minutes | Session expires; customer must verify again | BR-ID-04 |
| 10 | Customer has 2 vehicles | Shows all accessible vehicles; customer selects the incident vehicle | Assignment 2 |
| 11 | Authorized driver of a company vehicle logs in (Option A) | Full session: sees the company vehicle they may drive and its policy | BR-ID-06 |
| 12 | Customer's driving licence is expired | Flag "expired licence" for staff; customer continues | BR-ID-05 |
| 13 | Licence or vehicle registry is down | Verification marked "pending"; customer continues | BR-ID-05 |
| 14 | Registry details disagree with our records | Flag "discrepancy" for staff; customer continues | BR-ID-05 |
| 15 | Incident date falls in an older policy version | Uses the policy version effective on the incident date | BR-POL-02 |
| 16 | Customer changes the incident date | Looks up the policy version again for the new date | BR-POL-02 |
| 17 | No policy version covers the incident date | Flag "no active policy on incident date"; submission still allowed for human review | BR-POL-03 |

## 2. Entities (tables I own)

| Table | Purpose | Main fields |
|---|---|---|
| Customer | A real person | Id, FullName, CivilId, Mobile |
| | | |

## 3. Endpoints

| Method | Route | Input | Output | Who uses it |
|---|---|---|---|---|

## 4. States

## 5. Questions for team / trainer