# Assumed business rules: ASSUMED v0.1

> **Status:** assumed by the team with the trainer's permission, **pending product-owner
> confirmation**. Every value here is **fictional** and belongs to the fictitious insurer Aman
> Insurance. Nothing here describes real insurance law or a real product.
>
> Specs cite these rules by ID (for example `BR-COV-03`). If the product owner changes a value,
> update it here first, then raise an OpenSpec change for any affected spec.

Locale: timezone **Asia/Muscat (UTC+4)**, currency **OMR** (three decimals), interface in
English, and customer text in English, Arabic or mixed.

**AI boundary (applies to every rule below):** these rules let the system *display* coverage,
*flag* likely eligibility issues and *route* work. Only a human approves, rejects or pays.

## 1. Products and coverage (BR-COV)

**BR-COV-01:** There are four products: **Basic**, **Standard**, **Comprehensive** and **Premium**.

**BR-COV-02:** Coverage by claim component (limit / excess in OMR; ✗ = not covered):

| Component | Basic | Standard | Comprehensive | Premium |
|---|---|---|---|---|
| Third-party damage (property) | 5,000 / 0 | 10,000 / 0 | 25,000 / 0 | 50,000 / 0 |
| Own vehicle damage | ✗ | ✗ | Insured value / 50 | Insured value / 25 |
| Windscreen | ✗ | ✗ | 150 / 10 | 250 / 0 |
| Fire | ✗ | Insured value / 50 | Insured value / 50 | Insured value / 25 |
| Theft | ✗ | Insured value / 100 | Insured value / 100 | Insured value / 50 |
| Flood | ✗ | ✗ | Insured value / 75 | Insured value / 25 |
| Roadside assistance | ✗ | ✗ | ✗ | 4 call-outs per policy year, towing up to 100 km |

**BR-COV-03:** "Other / uncertain" has no automatic coverage view. It always goes to human review.

**BR-COV-04:** Conditions, shown as clauses and flagged (never auto-rejected) when not met:
- the incident is reported within **30 days** of the incident date;
- a theft is reported to the police within **48 hours** of discovery;
- the driver is the policyholder or an authorized driver named on the policy;
- the driver holds a valid licence on the incident date.

**BR-COV-05:** Exclusions (shown as clauses and flagged for human review): racing or speed
testing, intentional damage, driving under the influence, commercial use of a private-use
policy, and damage occurring outside the policy period.

**BR-COV-06:** An uncovered or uncertain component **can still be submitted**. It is flagged
"possible coverage issue" for the supervisor.

## 2. Policies and versions (BR-POL)

**BR-POL-01:** Policies run for 12 months. An endorsement during the term (vehicle, driver or
product change) creates a new **policy version** with its own effective dates.

**BR-POL-02:** Before the incident date is confirmed, show the **current** version. After it is
confirmed, use the version effective on the incident date. If the date changes, recompute.

**BR-POL-03:** If no version covers the incident date, flag "no active policy on incident date"
and allow submission for human review.

**BR-POL-04:** The insured value is fixed per policy version.

**BR-POL-05:** If the version covering the incident date is **lapsed** (or cancelled), flag "policy
lapsed on incident date" and allow submission for human review, as in BR-POL-03. A superseded
version still counts: it was the version in force on its own dates (decided by T2, 23 Dec).

## 3. Identification and sessions (BR-ID)

**BR-ID-01:** Option A, **full access**: mobile number and driving-licence number match the same
customer. The customer sees their permitted vehicles, policies and own claims.

**BR-ID-02:** Option B, **policy-only access**: policy number plus an OTP sent to the
policyholder's registered mobile. The user sees that one policy and its claims only, with no
profile, other vehicles or other policies.

**BR-ID-03:** OTP rules:
- 6 digits, valid for **5 minutes**;
- at most **3 attempts** per code;
- at most **3 codes per identifier in 15 minutes**, then a **15-minute lockout**;
- every failure message is generic ("We couldn't verify those details").

**BR-ID-04:** A verified session expires after **30 minutes** of inactivity.

**BR-ID-05:** Registry outcomes: if a licence or registration is expired, or registry details
disagree with ours, **flag it and continue**. If a registry is unavailable, mark the
verification **pending** and continue.

**BR-ID-06:** Party roles are distinct: policyholder, registered owner (an individual or a
company), authorized driver, and reporter (the verified person reporting the claim).

**BR-ID-07:** An authorised driver who is not the policyholder gets no access to that policy
through their own details (Option A). To report a claim on it, they sign in with the policy
number (Option B), using the code sent to the policyholder.

## 4. Incidents and drafts (BR-INC)

**BR-INC-01:** A draft is saved after every meaningful interaction and **expires after 30 days
without activity**. An expired draft is deleted with its messages and its Draft claim; nothing
was submitted, so nothing is kept (decided by T2, 7 Dec).

**BR-INC-02:** Relative dates and times ("yesterday evening") are resolved in Asia/Muscat
against the session date, then **confirmed by the customer**.

**BR-INC-03:** Unknown facts stay "unknown". The system never fills them with guesses.

**BR-INC-04:** One master incident holds one or more confirmed components. Overlapping damage is
not duplicated across components.

**BR-INC-05:** **Possible duplicate**: the same vehicle has an open draft or claim with an
incident date within **±2 days**, or a semantically similar description. Show an alert and let
the customer continue.

**BR-INC-06:** To leave the draft, the customer must have confirmed the **incident date**, given a
**location** and a **short description**, and confirmed **at least one component**. Every other
fact may stay "unknown" (decided by T2, 7 Dec).

**BR-INC-07:** Once the claim moves to Documents pending, its incident facts and components are
**locked**. Later corrections go through the supervisor (decided by T2, 7 Dec).

**BR-INC-08:** An AI component suggestion with confidence **below 0.6** is not offered. The
customer is offered "Other / uncertain" instead (BR-COV-03). The threshold is a configurable
setting (decided by T2, 7 Dec).

**BR-INC-09:** The incident date cannot be **after today** (Asia/Muscat). The customer is asked
again; the date is never saved (decided by T2, 23 Dec).

## 5. Documents (BR-DOC)

**BR-DOC-01:** Required documents per component (one combined checklist; a shared document is
uploaded once):

| Component | Required documents |
|---|---|
| Own vehicle damage, Third-party damage | Incident or police report, driving licence, vehicle registration, damage photographs |
| Windscreen | Damage photograph, vehicle registration, repair estimate |
| Fire | Incident report, vehicle registration, damage photographs |
| Theft | Police report, vehicle registration |
| Flood | Incident report, vehicle registration, damage photographs |
| Roadside assistance | Service receipt, vehicle registration |
| Other / uncertain | Checklist defined by the supervisor |

**BR-DOC-02:** File limits:
- allowed types are **PDF, JPEG and PNG**;
- at most **10 MB per file** and **25 files per claim**;
- damage photographs: at least **2** and at most **10**.

**BR-DOC-03:** Each document gets exactly one status: *accepted for intake*, *needs replacement*,
*missing information* or *manual verification pending*. Each status comes with a plain reason.

**BR-DOC-04:** If mandatory documents are missing at submission, the customer must complete
them **or** explicitly ask for a supervisor-review exception.

## 6. Submission, review and routing (BR-WF)

**BR-WF-01:** The claim reference format is `AMN-YYYY-NNNNNN`, for example `AMN-2026-000123`.
Submission is idempotent: a retried submit returns the same reference.

**BR-WF-02:** A new claim is assigned to the supervisor with the **fewest open claims**. Ties go
to the supervisor who has waited longest since their last assignment.

**BR-WF-03:** Department routing per component:

| Department | Components |
|---|---|
| Vehicle assessment | Own vehicle damage, windscreen, fire, flood |
| Third-party review | Third-party damage |
| Special investigation | Theft, or any claim with inconsistent or suspicious evidence flags |
| Roadside service | Roadside assistance |
| General review | Other / uncertain, and anything with policy verification pending |

**BR-WF-04:** Escalation to the senior supervisor happens when a claim is unassigned for more
than **1 working day**, or in supervisor review for more than **2 working days**. Working days
are Sunday to Thursday.

**BR-WF-05:** When more information is requested, the claim waits in *awaiting information* for
up to **14 days**, with a reminder on day 7. After that it returns to its reviewer, flagged.

**BR-WF-06:** The master claim is *resolved* only when every component is resolved.

## 7. Roles (BR-ROLE)

| Role | Can |
|---|---|
| Customer (full or policy-only) | Report, upload, submit and track their own claims within their session scope |
| Supervisor | Review, forward, return, reassign or escalate the claims in their queue |
| Senior supervisor | Everything a supervisor can do, across all queues, plus receive escalations |
| Department officer | Process components routed to their department: record findings, request info, approve or reject, close |
| Administrator | Manage configuration, users and departments. Cannot make claim decisions |
| Management viewer | Read-only dashboards and reports |

## 8. Notifications (BR-NOT)

**BR-NOT-01:** The customer is notified when the claim is received, documents are requested,
the status changes, and the claim is closed. Notifications go to a simulated channel
(an in-app inbox plus a delivery log). No real SMS or email is sent.

**BR-NOT-02:** Each event is delivered at most once per recipient (idempotent). Delivery is
retried up to **3 times** with backoff.

## 9. Synthetic seed data must include

- every product, with at least one policy that has **two or more versions**;
- an individual owner with **two vehicles**, and a **company vehicle** with two authorized drivers;
- one policy-only holder;
- an expired licence, an expired registration and a registry discrepancy;
- a lapsed policy;
- one existing open claim, to trigger duplicate detection.

## Open questions for the product owner

1. Are the coverage limits and excesses in BR-COV-02 acceptable for a demo?
2. Should Comprehensive include roadside assistance as an add-on?
3. Is ±2 days the right window for duplicate detection (BR-INC-05)?
4. Is a 14-day awaiting-information period with a day-7 reminder right (BR-WF-05)?
5. Can department officers reject a component directly, or only recommend rejection to a supervisor?
