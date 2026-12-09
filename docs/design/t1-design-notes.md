# T1 Design Notes: Identity, Vehicle and Policy Retrieval

Owner: T1 (@MohammedAlkahali)
Issue: #8
Consumers: T2 (verified context, policy version by incident date), T3 (IDs), T4 (policy search)

Tables and columns use snake_case in the `identity` schema (foundation D9).

## 1. Scenarios

| # | Scenario | Expected result | Rule |
|---|---|---|---|
| 1 | Option A: mobile + licence match, correct OTP | Full session (`customer-full`): sees own vehicles, policies and claims | BR-ID-01 |
| 2 | Option A: mobile and licence belong to different people | No OTP sent; generic message "We couldn't verify those details" | BR-ID-03 |
| 3 | Customer enters a wrong OTP | Generic message; attempt counted; can try again | BR-ID-03 |
| 4 | Customer enters a wrong OTP 3 times | Generic message; code cancelled; must request a new code | BR-ID-03 |
| 5 | Customer enters the OTP after 5 minutes | Generic message; code expired; must request a new code | BR-ID-03 |
| 6 | Customer requests a 4th OTP within 15 minutes | Generic message; no code sent; locked for 15 minutes | BR-ID-03 |
| 7 | Option B: policy number, correct OTP | Policy-only session (`customer-policy-only`): sees that one policy and its claims only | BR-ID-02 |
| 8 | Option B session requests the profile or another vehicle | Denied: returns "not found"; no personal details revealed | BR-ID-02 |
| 9 | Option B where the policyholder is a company | OTP goes to the company's registered mobile | BR-ID-02 |
| 10 | Two confirm requests for the same code arrive at once | Only one session is created | BR-ID-03 |
| 11 | Customer is inactive for 30 minutes | Session expires; customer must verify again | BR-ID-04 |
| 12 | Customer has 2 vehicles | Shows all accessible vehicles; customer selects the incident vehicle | Assignment 2 |
| 13 | Authorized driver of a company vehicle logs in (Option A) | Full session: sees the company vehicle they are named on and its policy | BR-ID-06 |
| 14 | Customer's driving licence is expired | Flag "expired licence" for staff; customer continues | BR-ID-05 |
| 15 | Licence or vehicle registry is down | Verification marked "pending"; customer continues | BR-ID-05 |
| 16 | Registry details disagree with our records | Flag "discrepancy" for staff; customer continues | BR-ID-05 |
| 17 | Incident date falls in an older policy version | Returns that version's product, vehicle, drivers and insured value | BR-POL-01, BR-POL-02 |
| 18 | Customer changes the incident date | Looks up the policy version again for the new date | BR-POL-02 |
| 19 | No policy version covers the incident date | Normal answer with the flag "no active policy on incident date"; the claim continues for human review | BR-POL-03 |

## 2. Entities (tables I own)

| Table | Purpose | Columns | Constraints |
|---|---|---|---|
| customer | A real person who can log in | id, full_name, civil_id, mobile, licence_number, licence_expiry | unique civil_id; unique licence_number |
| company | A company that owns vehicles or holds policies | id, name, registration_number, mobile | unique registration_number |
| vehicle | A car | id, plate_number, make, model, year, registration_expiry | unique plate_number |
| vehicle_owner | The registered owner of a vehicle (a person or a company) | id, vehicle_id, customer_id (or null), company_id (or null) | exactly one of customer_id or company_id; unique NULLS NOT DISTINCT (vehicle_id, customer_id, company_id) |
| policy | The insurance contract (the number never changes) | id, policy_number, policyholder_customer_id (or null), policyholder_company_id (or null) | unique policy_number; exactly one policyholder |
| policy_version | One period of a policy | id, policy_id, version_number, start_date, end_date, status, product_code, vehicle_id, insured_value | unique (policy_id, version_number); no overlapping dates per policy: exclusion constraint on (policy_id WITH =, daterange(start_date, end_date, '[]') WITH &&), which needs the `btree_gist` extension; both dates are included, so the next version starts the day after |
| policy_version_driver | An authorized driver named on one version | id, policy_version_id, customer_id | unique (policy_version_id, customer_id) |
| otp_challenge | One OTP code | id, method (A / B), customer_id (or null), policy_id (or null), mobile, code_hash, status, attempts, created_at, expires_at | exactly one of customer_id or policy_id; index (mobile, created_at) for the "3 codes in 15 minutes" check |
| verified_session | A logged-in customer and what they may see | id, role, customer_id (or null), policy_id (or null), created_at, last_activity_at, expires_at, verification_status, flags | exactly one of customer_id or policy_id |

**Product:** owned by T5 (`admin.product`, #61). I store `product_code`, T5's code, with no database foreign key: under D9, Identity migrates before Administration, so a foreign key would fail on a fresh database.

**Coverage (open):** who owns the coverage schedule (limit, excess, covered per component) is still open; see question 1. If it stays with T1, it is a `coverage_item` table with product_code, component (agreed category codes: own_vehicle_damage, third_party_damage, windscreen, fire, theft, flood, roadside_assistance, other_uncertain), is_covered, limit, excess.

**OTP confirm:** the code is consumed in one conditional update (status pending, not expired, attempts under 3, code matches), so two simultaneous confirms cannot both create a session.

## 3. Endpoints

All routes start with `/api/identity`. After login, every request sends the token; the customer never sends their own ID.

| # | Method | Route | Purpose | Input | Output | Who uses it |
|---|---|---|---|---|---|---|
| 1 | POST | /verification/start | Start login (Option A or B) and send OTP | Body. Method A: mobile + licence number. Method B: policy number | Challenge ID, masked mobile (e.g. ****1234), expiry time. Or the generic error | Customer chat |
| 2 | POST | /verification/confirm | Check the OTP and create the session | Body: challenge ID + 6-digit code | Token, role, expiry time. Or the generic error | Customer chat |
| 3 | GET | /session | Show the customer their session | Token | Role, verification status, flags | Customer chat |
| 4 | GET | /vehicles | Vehicles this session may see | Token | Id, plate, make, model, and the customer's link (owner / named driver). Option B: only the vehicle on that policy | Customer chat |
| 5 | GET | /policies | Policies this session may see | Token | Id, number, current product code, status. Option B: only that one policy | Customer chat |
| 6 | GET | /policies/{policyId} | One policy with its current version | Token + policyId | Policy, current version (dates, product code, vehicle, insured value). "Not found" if outside scope | Customer chat |
| 7 | GET | /policies/{policyId}/version?date= | The version active on the incident date | Token + policyId + incident date | policy_id, version_id, version_number, product_code, start_date, end_date, insured_value, and coverage per component (limit, excess, covered) unless coverage comes from T5. If no version matches: a normal answer with the flag "no active policy on incident date". "Not found" only if outside scope | T2 |
| 8 | GET | /policies/{policyId}/documents | Download the schedule and terms | Token + policyId | PDF file. "Not found" if outside scope | Customer chat |

**Token** (foundation D5): role `customer-full` or `customer-policy-only`, scope (customer ID or policy ID), session ID and expiry. The session ID lets the API check `last_activity_at` for the 30-minute rule (BR-ID-04). Other modules read the scope from the token or through my module contract (foundation open question 4, #64), not by calling `/session`.

### Registry mocks (fake government APIs, in `src/mocks/`)

Numbers go in the request body, not the URL, so they are not written to request logs (platform-operations: mask licence and policy numbers).

| # | Method | Route | Input (body) | Output | Who uses it |
|---|---|---|---|---|---|
| 9 | POST | /civil/lookup | civil_id | Name, status (valid / not found). If down: error, and we mark verification "pending" | Identity module |
| 10 | POST | /licences/lookup | licence_number | Holder name, valid / expired, expiry date. If down: error, and we mark "pending" | Identity module |
| 11 | POST | /vehicles/lookup | plate_number | Registered owner, registration valid / expired, expiry date. If down: error, and we mark "pending" | Identity module |

### AI (Python, Week 3)

| # | Method | Route | Purpose | Who uses it |
|---|---|---|---|---|
| 12 | POST | /ai/policy-assistant/ask | Answer a policy question with citations | Customer chat, T4 copilot |

## 4. States

**otp_challenge.status**
- pending → verified (correct code)
- pending → expired (after 5 minutes)
- pending → cancelled (3 wrong attempts)
- Lockout is not a status: 3 codes for the same mobile within 15 minutes, counted from `created_at`, blocks new codes for 15 minutes (BR-ID-03)

**verified_session**
- active → expired (30 minutes without activity, BR-ID-04)

**verified_session.verification_status**
- verified: registry checks passed
- flagged: expired licence, expired registration or a discrepancy (details in `flags`); the customer continues
- pending: a registry was unavailable; the customer continues (BR-ID-05)

## 5. Questions for team / trainer

1. (Team, with T5 #61 question 5 and T2 #62 question 1) Who owns the coverage schedule: T1 or T5?
2. (PO) Option B with a company policyholder: is the company's registered mobile the right OTP target?
3. (Team, with T4) T4's copilot needs policy search, but staff have no customer session. Do we need a staff policy lookup?
4. (Team) Where does the customer see the simulated OTP: inside the chat, or a separate "dev SMS inbox"?
5. (Team) Do the registry mocks run as a separate service, or inside the API?
6. (PO) Option B: should the reporter give their name when starting a claim?
7. (PO) The business rules list no policy statuses. `policy_version.status` (active / superseded / lapsed) is display-only, and the incident-date lookup uses the dates. Which statuses should a policy show?

## Later (OpenSpec change)

When this becomes the `add-identity-and-policy-retrieval` change, add a policy-assistant failure scenario and a scenario with an Arabic question (`openspec/config.yaml`).
