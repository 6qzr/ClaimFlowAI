# T5 design notes: rule, notification and metric data models

> This is the Day 2 proposal. What is built is in [t5-admin-contracts.md](t5-admin-contracts.md); where they differ, that file wins.

Issue [#12](https://github.com/6qzr/ClaimFlowAI/issues/12). Input for the
`add-admin-rules-and-events` OpenSpec change. Everything here is a proposal until that change
is approved. Business values come from `docs/product/assumed-business-rules.md` (ASSUMED v0.1).

## Data ownership

| Entity | Service | Schema | Migration owner |
|---|---|---|---|
| `department`, `staff_user`, `product`, `claim_category`, `document_type`, `document_rule`, `routing_rule`, `setting` | API | `admin` | T5 |
| `notification`, `delivery_attempt` | API | `admin` | T5 |
| `report_run` | AI | AI schema | T5 (Alembic) |
| `claim`, `claim_component`, `outbox_event`, `processed_event` | API | `business` | Shared; T5 only reads or uses them |

The `admin` schema follows design D9 (PR #60): one context per module, snake_case names.

## Configuration

| Table | Columns |
|---|---|
| `department` | `code` PK, `name`, `is_active` |
| `staff_user` | `id` PK, `username` unique, `display_name`, `role`, `department_code` (officers only), `is_active` |
| `product` | `code` PK, `name`, `is_active` |
| `claim_category` | `code` PK, `name`, `is_active` |
| `document_type` | `code` PK, `name` |
| `document_rule` | `category_code` + `document_type_code` PK, `min_files`, `max_files`, `alternative` (optional) |
| `routing_rule` | `code` PK (a category code or a flag), `department_code` |
| `setting` | `key` PK, `value`, `updated_at`, `updated_by` |

- Built so far: `document_rule` is the table `checklist_rules`. `document_type` is not built yet, so document codes are plain text.
- Rows are deactivated, never deleted, because old claims still refer to them.
- `role` uses the staff values of the access-roles spec. Sign-in and tokens are not T5's.

Seed data:

- Departments (BR-WF-03): vehicle assessment, third-party review, special investigation,
  roadside service, general review.
- Products (BR-COV-01): basic, standard, comprehensive, premium.
- Category codes (same as T2's design, #62): `own_vehicle_damage`, `third_party_damage`,
  `windscreen`, `fire`, `theft`, `flood`, `roadside_assistance`, `other_uncertain`.
- Document rules: BR-DOC-01; damage photographs 2 to 10 (BR-DOC-02).
- Routing: BR-WF-03, with flags `suspicious_evidence`, `inconsistent_evidence` and
  `policy_verification_pending`.
- Settings: `escalation.unassigned_working_days`=1, `escalation.review_working_days`=2 (BR-WF-04);
  `info_request.max_days`=14, `info_request.reminder_day`=7 (BR-WF-05);
  `notification.max_retries`=3 (BR-NOT-02); `upload.max_file_mb`=10,
  `upload.max_files_per_claim`=25, `upload.allowed_types`=pdf,jpeg,png (BR-DOC-02);
  `calendar.working_days`=sun,mon,tue,wed,thu (BR-WF-04);
  `classification.min_confidence`=0.6 (BR-INC-08, proposed by T2 in #62).

## Types and constraints

Types: codes, names and text are `text`; ids are `uuid`, except `recipient_id`, which takes T1's
customer ID type; times are `timestamptz`; counts are `int`; flags are `boolean`.

| Table | Constraint | Reason |
|---|---|---|
| `department`, `product`, `claim_category`, `document_type` | `code` is lowercase snake_case and never changes | Other modules store it |
| `staff_user` | `department_code` is set if and only if `role` is `department-officer` | access-roles: officers belong to one department |
| `document_rule` | foreign keys to category and document type; `0 < min_files <= max_files` | Rejects an impossible checklist |
| `routing_rule` | `code` is the key | One destination per category or flag |
| `setting` | the API accepts only seeded keys and checks each value's type and range | A typo cannot create a silent setting |
| `notification` | unique (`event_id`, `recipient_id`); index (`recipient_id`, `created_at`) | Deduplication and fast inbox reads |
| `delivery_attempt` | unique (`notification_id`, `attempt_no`) | A retry is recorded once |

## Endpoints

All under `/api/admin`. Errors use the shared problem format. Final shapes are published on
Day 5 ([#28](https://github.com/6qzr/ClaimFlowAI/issues/28)).

| Method and path | Who | Purpose |
|---|---|---|
| `GET`, `POST`, `PUT /departments`, `/users`, `/products`, `/categories` | administrator | Manage and deactivate records |
| `GET`, `PUT /document-rules`, `/routing-rules`, `/settings` | administrator | Manage rules |
| `GET /categories` | T2 module | Active categories |
| `GET /document-rules?categories=` | T3 module | Combined checklist rules |
| `GET /routing-rules` | T4 module | Where each component goes |
| `POST /notifications` | n8n | Create from an event; a repeat returns the existing one |
| `GET /notifications` | customer | Own inbox only |
| `GET /metrics/{volume,outstanding,aging,workload}` | management viewer | Dashboard numbers (BR-ROLE) |

The T2, T3 and T4 modules read categories and rules through T5's published module contract.
Whether that is an in-process interface or these endpoints is decided at the Day 5 sign-off
(foundation open question 4, #64), because no role allows one module to call another's
endpoints.

## Notifications

| Table | Columns |
|---|---|
| `notification` (the in-app inbox) | `id` PK, `event_id`, `event_type`, `claim_id`, `recipient_id`, `title`, `body`, `status` (pending, delivered, failed), `created_at`, `read_at` |
| `delivery_attempt` (the delivery log) | `id` PK, `notification_id`, `attempt_no`, `outcome`, `error_code`, `attempted_at` |

- `delivery_attempt.outcome` is `delivered` or `failed`; `attempt_no` starts at 1.
- Unique (`event_id`, `recipient_id`) makes a repeated event create nothing (BR-NOT-02).
- One first attempt plus up to 3 retries with backoff, then `failed`.

Events use the shared envelope: `eventId`, `type`, `occurredAt`, `correlationId`, `claimId`,
`version`, `payload`. Proposed types, to agree with T3 and T4:

| Type | Publisher | T5 action |
|---|---|---|
| `claim.received` | T3 | Acknowledge the customer |
| `claim.documents_requested` | T4 | Notify the customer |
| `claim.status_changed` | T4 | Notify with the customer label (design D7) |
| `claim.closed` | T4 | Notify the customer |
| `component.routed` | T4 | Run the department assignment workflow |
| `claim.escalated` | To agree (question 7) | Run the escalation workflow (BR-WF-04) |
| `claim.info_reminder_due` | To agree (question 7) | Remind the customer on day 7 (BR-WF-05) |

T5 needs `reporterId` and `claimReference` in each customer-facing `payload`.

## Metrics

Computed by C# on request. No metric tables. Drafts are excluded.

| Metric | Definition | Filters |
|---|---|---|
| Volume | Claims received in the period, per day and per category | date range, category |
| Outstanding | Claims not Resolved or Closed, per state; components not Approved, Rejected or Closed | department, category |
| Aging | Open claims by days since received: 0-2, 3-7, 8-14, over 14 (proposed buckets) | department |
| Workload | Open claims per supervisor; open components per department | department |

`report_run`: `id`, `period_date`, `metrics` (JSON), `narrative`, `status` (completed,
ai_unavailable), `model`, `created_at`. The AI receives only `metrics`.

## Acceptance scenarios

- **WHEN** an administrator changes a document rule **THEN** the next rule lookup returns it.
- **WHEN** a non-administrator tries to change a rule **THEN** it is denied and nothing changes.
- **WHEN** the same event arrives twice **THEN** the recipient has exactly one notification.
- **WHEN** delivery fails on every attempt **THEN** it is marked failed after 3 retries, and the
  claim is unchanged.
- **WHEN** a customer asks for another customer's notification **THEN** the answer is "not found".
- **WHEN** a management viewer opens metrics twice on unchanged data **THEN** the numbers match.
- **WHEN** the AI service is unavailable **THEN** metrics still show and the report is
  `ai_unavailable`.

## Sample input and output

`GET /api/admin/document-rules?categories=windscreen,theft`

```json
{
  "documents": [
    { "type": "damage_photo", "minFiles": 2, "maxFiles": 10 },
    { "type": "police_report", "minFiles": 1, "maxFiles": 1 },
    { "type": "repair_estimate", "minFiles": 1, "maxFiles": 1 },
    { "type": "vehicle_registration", "minFiles": 1, "maxFiles": 1 }
  ]
}
```

The windscreen photo minimum follows BR-DOC-02 pending question 1; the single-file maximums are
placeholders (question 2).

Event in:

```json
{
  "eventId": "6f1c2b9e-0000-4000-8000-000000000001",
  "type": "claim.received",
  "occurredAt": "2026-12-20T09:15:00+04:00",
  "correlationId": "6f1c2b9e-0000-4000-8000-0000000000aa",
  "claimId": "6f1c2b9e-0000-4000-8000-0000000000c1",
  "version": 1,
  "payload": { "reporterId": "cust-001", "claimReference": "AMN-2026-000123" }
}
```

Notification out:

```json
{
  "eventId": "6f1c2b9e-0000-4000-8000-000000000001",
  "recipientId": "cust-001",
  "title": "Claim received",
  "body": "We received claim AMN-2026-000123. This is not an approval.",
  "status": "delivered"
}
```

`GET /api/admin/metrics/outstanding` (synthetic numbers):

```json
{
  "generatedAt": "2026-12-20T10:00:00+04:00",
  "claimsByState": [
    { "state": "Supervisor review", "count": 4 },
    { "state": "Departmental processing", "count": 7 }
  ],
  "componentsByDepartment": [
    { "department": "vehicle_assessment", "count": 6 },
    { "department": "special_investigation", "count": 2 }
  ]
}
```

## Open questions

1. (PO) Windscreen needs "a damage photograph" (BR-DOC-01) but damage photographs need at least
   2 (BR-DOC-02). Which applies?
2. (PO) How many files may each non-photo document have?
3. (PO) Does a flag route in addition to the category's department, or instead of it?
4. (PO) Do rule changes affect claims already in progress?
5. (T1, PO) Who manages coverage schedules and policy versions? Not modelled here.
6. (T4) Is `staff_user` T5's table, with T4's sign-in reading it through an API?
7. (T4) Who applies routing and escalation rules, and who detects an overdue claim?
8. (Day 5 sign-off) Metrics data. T2's proposal: T5 reads the claim tables through the shared
   `business` context (task 2.4), read-only, without mapping them in `admin`. Supervisor
   assignments come through T4's contract.

9. (T4, T2) n8n calls the API, but the access-roles spec has no role for it. Which service
   identity does it use? Recorded as foundation open question 3 (#64).

Assignment rule BR-WF-02 (fewest open claims) is fixed behaviour for now, not configurable data.
The assignment asks for configurable assignment rules, so confirm that with the PO.
