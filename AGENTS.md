# AGENTS.md: how humans and coding agents work in ClaimFlow AI

Read this before changing anything. Product constraints (AI authority, service boundaries,
security, data ownership) live in [`openspec/config.yaml`](openspec/config.yaml) and apply here too.

## Spec first

No feature code without an approved OpenSpec change.

1. **Propose**: `openspec-propose` skill → `openspec/changes/<change-id>/` with `proposal.md`,
   `specs/<capability>/spec.md` (deltas), `design.md`, `tasks.md`.
2. **Validate**: `openspec validate <change-id> --strict` must pass.
3. **Review**: the PR is approved by a peer and by every consumer of a published contract.
4. **Apply**: `openspec-apply-change` works through `tasks.md`, ticking each task.
5. **Archive**: `openspec-archive-change` merges the deltas into `openspec/specs/`.

Change ids are verb-led kebab-case (`add-incident-draft-and-classification`). Each change has
one GitHub issue on the [project board](https://github.com/users/6qzr/projects/3), labelled
`owner:Tn` and `sprint:n`.

## Repository layout

| Path | Contents | Owner |
|---|---|---|
| `openspec/` | Specs (source of truth) and change proposals | Capability owner |
| `src/api/` | ASP.NET Core API, one module per work package | Module owner |
| `src/ai/` | FastAPI AI service, one module per work package | Module owner |
| `src/web/` | Angular app: customer portal, personnel tracker, admin | Screen owner |
| `src/mocks/` | Simulated civil, licence and vehicle registries | T1 |
| `contracts/` | OpenAPI files, event schemas and sample payloads | Interface owner |
| `n8n/` | Exported n8n workflows | T5 |
| `deploy/` | Dockerfiles, Compose, LiteLLM config | Release coordinator |
| `docs/` | Business rules, decisions (ADRs), AI usage logs, QA register | Shared |

## Git and pull requests

- `main` is protected. Work on short-lived branches: `feature/tN-<topic>`, `fix/tN-<topic>`,
  or `chore/<topic>` for shared work.
- Conventional commits: `feat(incident): save draft after each answer`. Scopes are module or
  capability names.
- Keep pull requests to about 200–400 changed lines. Split anything larger. Generated files
  are listed separately in the PR description.
- Each PR has one peer approval and green CI, and is squash-merged.
- **No AI attribution.** No `Co-Authored-By` trailers for AI tools and no "generated with"
  footers. Record AI help in your AI usage log instead.
- **Understand every PR you open or approve.** Have your agent walk you through it station by
  station: `/pr-walkthrough <n>` in Claude Code, or the prompt in
  [`docs/team/pr-walkthrough-prompt.md`](docs/team/pr-walkthrough-prompt.md) for any other agent.

## Definition of Ready

A task is ready when it has a clear outcome, an owner, its dependencies, acceptance criteria
(spec scenarios) and a sample input and output.

## Definition of Done

Reviewed and merged, with a working demo and evidence, docs and examples updated, schema and
migration updated, and basic developer verification complete. Full integrated acceptance
happens in Sprint 3.

## Data and secrets

- The repository is **public**. Commit only synthetic data. Never commit `.env` files, keys or
  real personal data. Copy `.env.example` to create your local `.env`.
- Each service migrates only its own schema: EF Core for business data, Alembic for AI data.

## Individual ownership

Each trainee owns a full vertical slice: Angular screens, C# endpoints and persistence, and
Python AI. Each trainee also makes at least two cross-module contributions. Keep
`docs/ai-usage-log/<Tn>.md` current with the prompt or plan, what was generated, what you
changed, how you verified it, and its limitations. You must be able to explain and modify
your module without AI help.

## Weekly roles

Team lead, architecture, integration, release and backlog coordinators rotate every week.
Everyone keeps their own module. Blockers go on the board and are escalated the same day.

## Useful commands

```
openspec list                  # active changes
openspec list --specs          # capabilities in the source of truth
openspec show <id>             # one change or spec
openspec validate --strict     # validate everything
openspec status --change <id>  # artifact progress of a change
```
