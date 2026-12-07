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
| Customer | A real person who can log in | Id, FullName, CivilId, Mobile, LicenceNumber, LicenceExpiry |
| Company | A company that owns vehicles | Id, Name, RegistrationNumber |
| Vehicle | A car | Id, PlateNumber, Make, Model, Year, RegistrationExpiry |
| VehicleParty | Links a person or company to a vehicle with a role (one row per link) | Id, VehicleId, CustomerId (or null), CompanyId (or null), Role (Owner / AuthorizedDriver) |
| Product | Basic, Standard, Comprehensive, Premium | Id, Code, Name |
| Policy | The insurance contract (number stays the same) | Id, PolicyNumber, ProductId, VehicleId, PolicyholderCustomerId (or null), PolicyholderCompanyId (or null) |
| PolicyVersion | One period of a policy with its own dates and value | Id, PolicyId, VersionNumber, StartDate, EndDate, Status, InsuredValue |
| CoverageItem | What a product covers: limit, excess | Id, ProductId, Component, IsCovered, Limit, Excess |
| OtpChallenge | One OTP code sent to a mobile | Id, Mobile, HashedCode, Method (A / B), CustomerId or PolicyId, ExpiresAt, Attempts, IsUsed, CreatedAt |
| VerifiedSession | A logged-in customer and what they may see | Id, Method (A / B), CustomerId (Option A), PolicyId (Option B), LastActivityAt, ExpiresAt, VerificationStatus (Verified / Pending), Flags |

Decision: CoverageItem belongs to Product, because every policy with the same product has the same coverage, so we store it once instead of copying it into every policy.



## 3. Endpoints

All routes start with `/api/identity`. After login, every request sends the session token; the customer never sends their own ID.

| # | Method | Route | Purpose | Input | Output | Who uses it |
|---|---|---|---|---|---|---|
| 1 | POST | /verification/start | Start login (Option A or B) and send OTP | Method A: mobile + licence number. Method B: policy number | Challenge ID, masked mobile (e.g. ****1234), expiry time. Or the generic error | Customer chat |
| 2 | POST | /verification/confirm | Check the OTP and create the session | Challenge ID + 6-digit code | Token, session type (A full / B policy-only), expiry time. Or the generic error | Customer chat |
| 3 | GET | /session | Who is logged in and what they may see | Token | Method (A/B), CustomerId or PolicyId, verification status (verified / pending), flags (expired licence, discrepancy) | T2, T3, T4 |
| 4 | GET | /vehicles | Vehicles this session may see | Token | List of vehicles: Id, plate, make, model, role (owner / driver). Option B: only the vehicle on that policy | Customer chat, T2 |
| 5 | GET | /policies | Policies this session may see | Token | List of policies: Id, number, product, status. Option B: only that one policy | Customer chat |
| 6 | GET | /policies/{policyId} | One policy with its current version and coverage | Token + policyId | Policy details, current version (dates, insured value), coverage items (limit, excess). "Not found" if outside scope | Customer chat |
| 7 | GET | /policies/{policyId}/version?date= | The policy version active on the incident date | Token + policyId + incident date | Version number, start/end date, insured value. If none: flag "no active policy on incident date" | T2 |
| 8 | GET | /policies/{policyId}/documents | Download the policy schedule and terms | Token + policyId | PDF file. "Not found" if outside scope | Customer chat |

### Registry mocks (fake government APIs, in `src/mocks/`)

| # | Method | Route | Input | Output | Who uses it |
|---|---|---|---|---|---|
| 9 | GET | /civil/{civilId} | Civil ID | Name, status (valid / not found). If down: error, and we mark verification "pending" | My Identity module |
| 10 | GET | /licences/{licenceNumber} | Licence number | Holder name, valid / expired, expiry date. If down: error, and we mark "pending" | My Identity module |
| 11 | GET | /vehicles/{plateNumber} | Plate number | Registered owner, registration valid / expired, expiry date. If down: error, and we mark "pending" | My Identity module |

### AI (Python, Week 3)

| # | Method | Route | Purpose | Who uses it |
|---|---|---|---|---|
| 12 | POST | /ai/policy-assistant/ask | Answer a policy question with citations | Customer chat, T4 copilot |



## 4. States

**OTP challenge**
Pending → Verified (correct code)
Pending → Expired (after 5 minutes)
Pending → Cancelled (3 wrong attempts)
Locked: 3 codes requested for the same identifier within 15 minutes, for 15 minutes (BR-ID-03)

**Session**
Active → Expired (30 minutes without activity, BR-ID-04)

**Verification status (on the session)**
Verified: registry checks passed
Flagged: expired licence, expired registration or a discrepancy; the customer continues
Pending: a registry was unavailable; the customer continues (BR-ID-05)

## 5. Questions for team / trainer

1. Where does the customer see the simulated OTP: inside the chat, or a separate "dev SMS inbox"?
2. Company vehicles: does the authorized driver log in with Option A using their own mobile and licence?
3. Do the registry mocks run as a separate service, or inside the API?
4. Token: which fields do T2, T3 and T4 need from the customer token? (agree with T4, who sets up the signing key)
5. Option B: should the reporter give their name when they start a claim, since we don't know who they are?