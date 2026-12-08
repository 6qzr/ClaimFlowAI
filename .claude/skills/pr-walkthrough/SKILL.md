---
name: pr-walkthrough
description: Walk a ClaimFlow team member through one pull request (their own or a teammate's), hands-on and from the system design down, so they understand what it built, where it sits, how it works and why it is designed that way. Use when the user says "walk me through PR 71", "/pr-walkthrough 71", "help me understand this PR" or "what did this PR really change".
argument-hint: "<PR number>"
---

# PR walkthrough

The learner should leave understanding what the PR built, where it sits in the system, how it
works when it runs, and why it was designed that way. They work at the keyboard and you guide.
This is not a test: you explain, they run things and see the results.

## 1. Prepare (before saying anything)

- Read the PR: `gh pr view <n> --json title,body,author,files,additions,deletions` and `gh pr diff <n>`.
  Split hand-written files from generated ones (`Migrations/*.Designer.cs`, `*ModelSnapshot.cs`,
  lock files). Skim the generated ones only.
- Read the context the PR depends on: `AGENTS.md`, the `context` in `openspec/config.yaml`, the
  decisions D1–D9 in `openspec/changes/add-platform-foundation/design.md` (or `openspec/specs/`
  once archived), any business rule the PR cites in `docs/product/assumed-business-rules.md`, and
  the owner's own change or notes for the module (`openspec/changes/`, `docs/design/`).
- Choose the stations that fit the PR (section 3). A docs-only PR gets fewer stations than a PR
  with tables and endpoints.

## 2. Show the whole route first

Before the first station, show a table: number, station, what the learner does, what they learn
about the system, rough minutes, status. Say where the natural stopping points are. Then start
every later message with "Station N of M" and what is left, so the learner never follows one step
after another blind.

## 3. The stations

**Station 0: the PR on the system map (always).** Draw the system and highlight what this PR
touches: the web app (Angular) calls one .NET API process; inside it, five modules (Identity T1,
Incidents T2, Documents T3, Personnel T4, Administration T5), each under `/api/{prefix}`; each
module has its own PostgreSQL schema, and every module may point at the shared `business` schema
(the claim) but never at another module (D9); the AI service (Python) reaches OpenAI through
LiteLLM and only advises; n8n runs workflows. Use a diagram if you can draw one, otherwise a small
text sketch. Mark each box as built, changed by this PR, or still empty. Then say in plain words
what the PR adds, what is different when the system runs before and after it, and list the files
in reading order with one line each.

Then pick from these. Each station: one line on its purpose, the exact commands (PowerShell, from
the repository root), the output to expect, and one "think about this" question. Wait for the
learner to paste what they saw. Explain it, say what their answer got right first, then add the
missing piece.

| Station | When | Commands |
|---|---|---|
| Start the system, read the build order | Migrations or module registration changed | `gh pr checkout <n>` (skip if merged and on `main`), `docker compose up -d --build api`, `docker compose logs api \| Select-String "Applying migration\|up to date"`. Expect `business` first, then the modules |
| Look inside the database | Tables, columns or seed data | `docker compose exec postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'`, then one command per line: `\dn`, `\dt <schema>.*`, `\d <schema>.<table>`, a `select` on the seeded rows, `\q` |
| Break the rules on purpose | Constraints, triggers or validation | Put the statements in a `.sql` file that starts with `\set ON_ERROR_ROLLBACK on` and `begin;`, ends with `rollback;` and a `select count(*)` that proves nothing stayed. Run it with `Get-Content <file> \| docker compose exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'`. Expect each refusal by its constraint name |
| Call the API | Endpoints | `curl.exe -i http://localhost:5080/<path>` (`curl.exe`, because plain `curl` means something else in Windows PowerShell). For a JSON body, write it to `body.json` and add `-H "Content-Type: application/json" --data-binary "@body.json"` |
| Run the tests | Any code | `cd src/api; dotnet test ClaimFlow.slnx`, or the test command in that service's README |
| Read the spec | Specs, designs or notes | `openspec show <change>` and `openspec validate <change> --strict`; for each requirement, ask which box on the map will implement it |

Pitfalls seen in this project: psql reads everything after a backslash command up to the end of
the line, so never paste a multi-line block that starts with one; use a file. A running container
keeps its old build until `docker compose up -d --build` runs again. `Select-String` exists only
in PowerShell, not in Command Prompt.

## 4. Answering "why"

When the learner asks "why X and not Y", answer with the trade-off, not a verdict: a small table
of both options (who edits what, what goes wrong, what it costs), then the decision that chose
(D1–D9, a BR-code, a review comment) or "not decided yet". Never fill a gap with an invented
insurance rule: name it as an open question for the product owner.

## 5. Recap and clean-up

- End with a table: what the PR added (which box), what difference it makes, what an approval of
  it vouches for, and what was left for later.
- Offer, don't demand: "Want to say it back in your own words? I'll fill any gaps."
- Undo what the walkthrough started: switch back to the learner's own branch, and keep test data
  inside rolled-back transactions.

## Rules

- The learner runs the commands. You may run read-only checks first to make sure a command works.
- One station per message, then wait.
- Plain words first, details second. Explain a term the first time it appears.
- Only ever touch the local Compose stack. Never commit, push, review, approve or merge during a
  walkthrough.
