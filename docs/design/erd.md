# ClaimFlow ERD: the whole database (draft for the Day 5 sign-off)

> **Status: DRAFT, for the team to review.** Put together on 9 Dec from the five Day 1–2
> designs: [T1](t1-design-notes.md), T2 and T3 (kept in the tag `ai-baseline-9dec`),
> [T4](t4-workflow-design.md) and [T5](t5-data-models.md). Each owner checks their own area and
> the open questions at the end. Nothing here is decided until the Day 5 sign-off.

## What changed since the designs were written

The designs assumed a schema per module and **no foreign keys between modules** (old decision
D9). The restart has **one `ClaimFlowContext`**, so every table lives in one database model and
real foreign keys between areas are possible. Where a design stored a plain code "because the
other module migrates later", this ERD shows the link as a **proposed foreign key** (open question 3).

Names follow the new layout: one C# class per table in `Backend/ClaimFlow.Api/Models/`,
PascalCase, singular (`ClaimDocument`). In the database the same table is `claim_documents`
(snake_case, question 7).

## 1. Overview

Every area hangs off `Claim`. Read `||--o{` as "one to zero or more", `||--|{` as "one to one
or more", `|o--o{` as "zero or one to zero or more" and `||--o|` as "one to zero or one".

```mermaid
erDiagram
    %% Core claim (T2 creates the claim; later owners add columns and statuses)
    Claim ||--o{ IncidentFact : "described by"
    Claim ||--o{ IncidentMessage : "conversation"
    Claim ||--o{ ComponentSuggestion : "AI suggests"
    Claim ||--o{ ClaimComponent : "contains"
    Claim ||--o{ ComponentSuggestion : "AI advice"
    Claim ||--o{ ClaimAuditEntry : "status history"

    %% T1 identity, vehicle and policy
    Customer |o--o{ VehicleOwner : "owns"
    Company |o--o{ VehicleOwner : "owns"
    Vehicle ||--o{ VehicleOwner : "registered to"
    Customer |o--o{ Policy : "holds"
    Company |o--o{ Policy : "holds"
    Policy ||--|{ PolicyVersion : "periods"
    Vehicle ||--o{ PolicyVersion : "insured on"
    PolicyVersion ||--o{ PolicyVersionDriver : "authorized drivers"
    Customer ||--o{ PolicyVersionDriver : "named on"
    Customer |o--o{ OtpChallenge : "method A"
    Policy |o--o{ OtpChallenge : "method B"
    Customer |o--o{ VerifiedSession : "signed in as"
    Policy |o--o{ VerifiedSession : "policy-only access"
    PolicyVersion |o--o{ Claim : "covers (Day 8)"
    Vehicle |o--o{ Claim : "happened to"

    %% T3 documents and receipt
    Claim ||--o{ ChecklistItem : "needs"
    Claim ||--o{ ClaimDocument : "evidence"
    ClaimDocument ||--|{ DocumentFile : "versions"
    DocumentFile ||--o| DocumentAnalysis : "AI result"
    Claim ||--o| ClaimSubmission : "submitted once"

    %% T4 personnel workflow
    Claim ||--o{ ClaimAssignment : "assigned"
    ClaimComponent |o--o{ ClaimAssignment : "routed to department"
    Claim ||--o{ WorkflowAction : "actions"
    ClaimAssignment |o--o{ WorkflowAction : "records"
    ClaimComponent ||--o| ComponentDecision : "final decision"
    ClaimAssignment ||--o{ ComponentDecision : "made in"
    ClaimAssignment ||--o{ InformationRequest : "asks customer"

    %% T5 administration (proposed foreign keys into other areas)
    Department ||--o{ StaffUser : "officers"
    ClaimCategory ||--o{ DocumentRule : "requires"
    DocumentType ||--o{ DocumentRule : "rule for"
    ClaimCategory |o--o{ RoutingRule : "routes"
    Department ||--o{ RoutingRule : "target"
    Notification ||--o{ DeliveryAttempt : "retries"
    Product ||--o{ PolicyVersion : "product of"
    ClaimCategory ||--o{ ClaimComponent : "category"
    ClaimCategory ||--o{ ComponentSuggestion : "category"
    DocumentType ||--o{ ChecklistItem : "type"
    DocumentType ||--o{ ClaimDocument : "type"
    StaffUser |o--o{ ClaimAssignment : "assignee"
    Department |o--o{ ClaimAssignment : "department"
    StaffUser ||--o{ ComponentDecision : "decided by"
```

`Setting` (key and value) stands alone and has no links.

## 2. Tables by owner

**Bold** = already in the code on the manual track. Everything else is proposed.
FK = foreign key; UK = unique.

### Core claim: T2 creates it, everyone uses it

| Table | Columns | Notes |
|---|---|---|
| **`Claim`** | **Id**, **Status**, **ReporterId**, **CreatedAt**, **LastActivityAt**; later: `PolicyVersionId` FK (T2, Day 8), **`Reference`** UK (T3, BR-WF-01, at submission) | Statuses grow as owners need them (open question 9) |
| **`IncidentFact`** | **Id**, **ClaimId** FK, **Name**, **Value**, **State**, **Source**, **SourceText**; UK (ClaimId, Name) | One row per fact; unknown stays unknown (BR-INC-03) |
| **`IncidentMessage`** | **Id**, **ClaimId** FK, **Seq**, **Author**, **Text**, **CreatedAt**; UK (ClaimId, Seq) | |
| `ComponentSuggestion` | Id, ClaimId FK, CategoryCode FK, Confidence, Reason, Status | T2, Day 9; under 0.6 not offered (BR-INC-08) |
| `ClaimComponent` | Id, ClaimId FK, CategoryCode FK, Status, CreatedAt, UpdatedAt | Created when the customer confirms components. Owner: open question 1 |
| `ComponentSuggestion` | Id, ClaimId FK, Description, Model, Threshold, Scores (JSON: code, confidence), Accepted (codes), CreatedAt | What the AI suggested for a description and which suggestions the customer kept (BR-INC-08). Owner: T2 |
| `ClaimAuditEntry` | Id, ClaimId FK, ComponentId (nullable), FromStatus, ToStatus, ActorId, ActorRole, Reason, CreatedAt | Every lifecycle change. Owner: open question 2 |

### T2: policy assistant (#191, docs/design/t2-policy-assistant.md)

| Table | Columns | Notes |
|---|---|---|
| **`PolicyQuestion`** | **Id**, **Subject**, **PolicyId** FK, **Question**, **Status**, **Answer**, **CitedChunkIds**, **Model**, **AskedAt** | Every question and answer, for audit |
| **`policy_documents`** | **id**, **product_code** (null = general conditions), **title**, **version**, **source_file** UK, **loaded_at** | SQL only, written by the AI service's `ingest`; not in the EF model |
| **`policy_chunks`** | **id**, **document_id** FK, **product_code**, **clause**, **heading**, **text**, **embedding** vector(256) | One row per clause; HNSW index for the search |

### T1: identity, vehicle and policy

| Table | Columns | Notes |
|---|---|---|
| `Customer` | Id, FullName, CivilId UK, Mobile, LicenceNumber UK, LicenceExpiry | |
| `Company` | Id, Name, RegistrationNumber UK, Mobile | |
| `Vehicle` | Id, PlateNumber UK, Make, Model, Year, RegistrationExpiry | |
| `VehicleOwner` | Id, VehicleId FK, CustomerId FK or CompanyId FK | Exactly one owner kind |
| `Policy` | Id, PolicyNumber UK, HolderCustomerId FK or HolderCompanyId FK | Exactly one holder |
| `PolicyVersion` | Id, PolicyId FK, VersionNumber, StartDate, EndDate, Status, ProductCode FK, VehicleId FK, InsuredValue | No overlapping dates per policy (exclusion constraint) |
| `PolicyVersionDriver` | Id, PolicyVersionId FK, CustomerId FK; UK both | |
| `OtpChallenge` | Id, Method, CustomerId FK or PolicyId FK, Mobile, CodeHash, Status, Attempts, CreatedAt, ExpiresAt | |
| `VerifiedSession` | Id, Role, CustomerId FK or PolicyId FK, CreatedAt, LastActivityAt, ExpiresAt, VerificationStatus, Flags | |

### T3: documents and receipt

| Table | Columns | Notes |
|---|---|---|
| `ChecklistItem` | Id, ClaimId FK, DocumentTypeCode FK, RequiredBy, MinFiles, MaxFiles, Mandatory; UK (ClaimId, DocumentTypeCode) | Built from T5's `DocumentRule` |
| `ClaimDocument` | Id, ClaimId FK, DocumentTypeCode FK, CurrentVersion, Status, Reason, Flags | One status per document (BR-DOC-03) |
| `DocumentFile` | Id, DocumentId FK, Version, StorageKey, OriginalName, ContentType, SizeBytes, Sha256, UploadedBy, UploadedAt; UK (DocumentId, Version) | |
| `DocumentAnalysis` | FileId FK (also the key), DetectedType, Fields, ReadQuality, Flags, AiStatus, AnalysedAt | AI only advises |
| **`ClaimSubmission`** | **ClaimId** (FK and key), **ExceptionRequested**, **ExceptionReason**, **SubmittedBy**, **SubmittedAt** | One per claim |

### T4: personnel workflow

| Table | Columns | Notes |
|---|---|---|
| `ClaimAssignment` | Id, ClaimId FK, ComponentId FK (department only), AssignedUserId FK, DepartmentCode FK, AssignmentType, Status, AssignedAt, CompletedAt | One active supervisor per claim, one active department per component |
| `WorkflowAction` | Id, ClaimId FK, AssignmentId FK (nullable), ActorId, ActorRole, Action, Reason, Details, CorrelationId, CreatedAt | Assign, reassign, escalate; not lifecycle changes |
| `ComponentDecision` | Id, ComponentId FK UK, AssignmentId FK, DecidedBy FK, Decision, Reason, DecidedAt | People decide, never AI |
| `InformationRequest` | Id, AssignmentId FK, RequestedBy, Description, PreviousStatus, Status, RequestedAt, DueAt, RespondedAt | 14 days, reminder on day 7 (BR-WF-05) |

### T5: administration, notifications

| Table | Columns | Notes |
|---|---|---|
| `Department` | Code (key), Name, IsActive | Deactivated, never deleted |
| `StaffUser` | Id, Username UK, DisplayName, Role, DepartmentCode FK (officers only), IsActive | |
| `Product` | Code (key), Name, IsActive | basic, standard, comprehensive, premium |
| `ClaimCategory` | Code (key), Name, IsActive | The eight agreed codes |
| `DocumentType` | Code (key), Name | |
| `DocumentRule` | CategoryCode FK + DocumentTypeCode FK (key), MinFiles, MaxFiles | |
| `RoutingRule` | Id, CategoryCode FK or Flag, DepartmentCode FK | Exactly one of category and flag |
| `Setting` | Key (key), Value, UpdatedAt, UpdatedBy | |
| `Notification` | Id, EventId, RecipientId, Channel, Body, Status, CreatedAt; UK (EventId, RecipientId) | Simulated channel |
| `DeliveryAttempt` | Id, NotificationId FK, AttemptNo, Outcome, AttemptedAt; UK (NotificationId, AttemptNo) | Up to 3 retries (BR-NOT-02) |

**Not in this ERD:** the Python AI service's own tables (graph state, AI runs, report runs),
which live outside `ClaimFlowContext`; and the first attempt's platform tables (`OutboxEvent`,
`ProcessedEvent`, `IdempotencyRecord`), see open question 6.

## 3. Open questions for the Day 5 sign-off

1. **Who owns `ClaimComponent`?** It appears in the T2, T4 and T5 designs. T2's Day 2 task names
   "claim component entities" and T2 creates the rows when the customer confirms (Day 9).
   Proposal: T2 owns the table; T4 adds its own statuses.
   **Built (#118):** T2 creates `claim_components` (claim, T5 category, status `Confirmed`), unique
   per claim and category (BR-INC-04). T4 adds its department statuses to `ComponentStatus`.
2. **Who owns `ClaimAuditEntry`?** Every area changes claim status. Proposal: one shared helper
   writes it, and the first owner who changes a status (T3 at submission) creates the table.
3. **Real foreign keys between areas, or plain codes?** One context now allows FKs such as
   `PolicyVersion.ProductCode → Product`, `ChecklistItem.DocumentTypeCode → DocumentType`,
   `ClaimComponent.CategoryCode → ClaimCategory` and `ClaimAssignment.DepartmentCode → Department`.
   An FK means the target table's migration must exist first, so T5's configuration tables
   become an early dependency for T1, T2, T3 and T4.
4. **`Claim.ReporterId`:** a string until T1's sign-in exists. Should it become `CustomerId`
   (FK)? A policy-only session (OTP method B) has no customer row, so it may need the policy
   instead (T1 and T2).
5. **Coverage schedule** (limit, excess, covered per component): T1 or T5? Still open from T1's
   design, question 1.
6. **Platform tables:** do we still need outbox, processed events and idempotency records in
   one process? T3's Day 9 task needs idempotency for the receipt; proposal: T3 adds only that.
7. ~~**Naming in the database.**~~ **Decided 9 Dec (T2, architecture this week):** snake_case
   through `EFCore.NamingConventions`, turned on in `Program.cs` before the first migration. C#
   keeps PascalCase (`IncidentFact.ClaimId`); the database gets `incident_facts.claim_id`.
8. **Enums as integers or strings:** one rule for everyone. Strings are readable in psql and
   safe to reorder.
9. **Claim statuses:** the first attempt used Draft, DocumentsPending, Received,
   SupervisorReview, DepartmentalProcessing, AwaitingInformation, Resolved, Closed. Agree the
   list now; each owner adds a value when their code first uses it.
