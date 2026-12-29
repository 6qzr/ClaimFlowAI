# Contract register and freeze (Day 20, Thu 31 Dec)

Every hand-off between teams is listed here with its contract doc. From Day 20 the contracts are
frozen: teams build against them without waiting for each other, and nobody changes one silently.

## The register

| Contract | Owner | Used by | Contract doc | State on 28 Dec |
|---|---|---|---|---|
| Identity, session and policy lookup | T4 (T1's module) | T2, T3 | [t1-identity-contracts.md](t1-identity-contracts.md) | Ready |
| Incident draft: facts, car, policy, components, warnings | T2 | T3, T4 | [t2-incident-contracts.md](t2-incident-contracts.md) | Ready |
| Customer chat shell: how steps plug in | T2 | T3, T4 | [chat-shell.md](chat-shell.md) | Ready |
| Documents, readiness and claim receipt | T3 | T4, T5 | [t3-document-upload.md](t3-document-upload.md), [t3-intake-readiness.md](t3-intake-readiness.md), [t3-claim-receipt.md](t3-claim-receipt.md) | 3 endpoints missing |
| Personnel workflow: queues, transitions, department decisions | T4 | T2, T5 | [t4-personnel-contracts.md](t4-personnel-contracts.md), [t4-workflow-design.md](t4-workflow-design.md) | 4 endpoints missing |
| Admin: rules, settings, events, metrics, staff | T5 | T2, T3, T4 | [t5-admin-contracts.md](t5-admin-contracts.md), [t5-data-models.md](t5-data-models.md) | 6 endpoints missing |
| AI service: component suggestion | T2 | T4, T5 | [ai-service.md](ai-service.md) | Ready |
| AI component suggestion in the .NET API (#189) | T2 | T4 (supervisor view), T5 (threshold setting) | [t2-incident-contracts.md](t2-incident-contracts.md) | Ready (code in #190) |
| Policy assistant with citations (#191) | T2 | T4 (status screen, staff copilot) | [t2-policy-assistant.md](t2-policy-assistant.md) | Ready (code in Sprint 3) |
| Database schema | Each table's owner | Everyone | [erd.md](erd.md) | Ready |

### Endpoints still without a contract

`scripts/check_contracts.py` lists them; each owner writes the contract and removes the line from
`KNOWN_GAPS` in the same pull request.

| Owner | Endpoints |
|---|---|
| T3 | `GET /api/documents/claims/{claimId}/checklist`, `POST /api/documents/claims/{claimId}/documents`, `POST /api/documents/{documentId}/files` |
| T4 | `POST /api/personnel/login`, `GET /api/personnel/claims/{reference}`, `POST /api/personnel/claims/{reference}/transitions`, `GET /api/personnel/department/claims/{reference}` |
| T5 | `GET`, `POST /api/admin/users`, `PUT /api/admin/users/{id}`, `GET`, `POST /api/admin/departments`, `PUT /api/admin/departments/{code}` |

## Sign-off

Each team confirms every contract it uses with one comment on
[#188](https://github.com/6qzr/ClaimFlowAI/issues/188), for example:

> T4 uses the incident draft contract as written.

or names what is wrong, so the owner fixes it before Day 20. The lead ticks it here.

| Contract | T2 | T3 | T4 | T5 |
|---|---|---|---|---|
| Identity, session and policy lookup | ☐ | ☐ | owner | |
| Incident draft | owner | ☐ | ☐ | |
| Customer chat shell | owner | ☐ | ☐ | |
| Documents, readiness and receipt | | owner | ☐ | ☐ |
| Personnel workflow | ☐ | | owner | ☐ |
| Admin: rules, settings, events, staff | ☐ | ☐ | ☐ | owner |
| AI service | owner | | ☐ | ☐ |
| Policy assistant | owner | | ☐ | |

## Changing a contract after the freeze

| Kind of change | Examples | What it needs |
|---|---|---|
| **Adding** | A new endpoint, a new optional field, a new error message | Update the contract doc in the same pull request and name the change in its description. |
| **Breaking** | Renaming or removing a field, changing a status code or a field's meaning, a new required input | First an issue that names every consumer, then the lead's approval and each consumer's OK, then the pull request. |
| **Fixing a doc** | The doc and the code disagree | Fix whichever is wrong and tell the consumers in the pull request. |

Two checks back this up:

- **CI** runs `scripts/check_contracts.py`: a new endpoint without a contract fails the build.
- **CODEOWNERS** asks the lead to review every change to `docs/design/`, the controllers, the DTOs
  and the AI routers.
