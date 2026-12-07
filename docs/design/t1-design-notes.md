# T1 Design Notes: Identity, Vehicle and Policy Retrieval

Owner: T1 (@MohammedAlkahali)
Issue: #8
Consumers: T2 (verified context, policy by date), T3 (IDs), T4 (policy search)

## 1. Scenarios

| # | Scenario | Expected result | Rule |
|---|---|---|---|
| 1 | Option A: mobile + licence match, correct OTP | Full session: sees own vehicles, policies, claims | BR-ID-01 |
| 2 | | | |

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