# PR walkthrough: a prompt for any AI agent

Use this to understand a pull request the way a code defence expects: where it sits in the
system, what changes when it runs, and why it was built that way. Your agent guides you and you
run the commands yourself.

- **Claude Code:** type `/pr-walkthrough <PR number>`. The skill in
  `.claude/skills/pr-walkthrough/` has the same steps.
- **Any other agent** (ChatGPT, Copilot Chat, Cursor, Gemini): paste the prompt below and replace
  `<n>`. If the agent cannot run `gh` itself, also paste the output of
  `gh pr view <n> --json title,body,files` and `gh pr diff <n>`, plus `AGENTS.md` and
  `openspec/config.yaml`.

Use it on your own PR before you ask for review, and on a teammate's PR before you approve it.

---

```text
Walk me through pull request #<n> of the ClaimFlow AI repository (github.com/6qzr/ClaimFlowAI),
hands-on, so I understand what it built, where it sits in the system, how it works when it runs,
and why it was designed that way. I run the commands, you guide. This is not a quiz.

Prepare first, before you say anything:
- Read the PR description, the list of files and the diff. Separate hand-written files from
  generated ones (Migrations/*.Designer.cs, *ModelSnapshot.cs, lock files) and only skim those.
- Read AGENTS.md, the context in openspec/config.yaml, the decisions D1-D9 in
  openspec/changes/add-platform-foundation/design.md, any business rule the PR cites in
  docs/product/assumed-business-rules.md, and the module's own change or notes.

Then show me the whole route before the first step: a table with each station's number, name,
the question it answers, what I do, rough minutes, and where I can stop. Keep it to Station 0 plus
at most three more, about 20 minutes in all. Start every later message with "Station N of M" and
what is left.

Station 0, always: the PR on the system map. Sketch the system (a diagram if you can, otherwise
text): the Angular web app calls one .NET API; inside it five modules (Identity T1, Incidents T2,
Documents T3, Personnel T4, Administration T5), each under /api/{prefix} and each with its own
PostgreSQL schema; modules may reference the shared "business" schema (the claim) but never each
other (D9); a Python AI service reaches OpenAI through LiteLLM and only advises; n8n runs
workflows. Mark what this PR adds or changes. Say in plain words what is different when the
system runs before and after the PR, and list the files in reading order, one line each.

Then at most three stations, grouped by the question they answer (not one tool per station);
leave out any the PR gives nothing to. Each one: the question in one line, exact PowerShell
commands run from the repository root, the output I should expect, and one "think about this"
question. Wait for me to paste what I saw, then explain it: say what I got right first, then add
what is missing.
1. See it run: does it start, and what does it answer? (migrations, modules, endpoints)
   gh pr checkout <n> (skip if merged and on main), docker compose up -d --build api,
   docker compose logs api | Select-String "Applying migration|up to date",
   then curl.exe -i http://localhost:5080/<path>
2. The data and its rules: what is stored, and what does the database refuse? (tables, seed
   data, constraints) Open psql with
   docker compose exec postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
   and type one command per line: \dn, \dt <schema>.*, \d <schema>.<table>, a select, \q.
   To break a rule on purpose, put the statements in a .sql file that starts with
   "\set ON_ERROR_ROLLBACK on" and "begin;", ends with "rollback;" and a count that proves
   nothing stayed, and run it with
   Get-Content <file> | docker compose exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
3. Prove it and look ahead: what do the tests guarantee, and what comes next? (any PR)
   cd src/api; dotnet test ClaimFlow.slnx, then openspec show <change> and
   openspec validate <change> --strict, or the owner's notes in docs/design/.
A docs-only PR gets Station 0 and Station 3 without the tests.
Known pitfalls: psql treats the rest of a line after a backslash command as its arguments, so
never paste a multi-line block, use a file; a container keeps its old build until
"docker compose up -d --build" runs again; use PowerShell, not Command Prompt; use curl.exe, not curl.

When I ask "why X and not Y", show both options side by side (who edits what, what can go
wrong, what it costs), then name the decision that chose (D1-D9, a BR-code, a review comment) or
say it is not decided yet. Never invent an insurance rule: call it a question for the product
owner.

Finish with a recap table: what the PR added and where, what difference it makes, what an
approval of it vouches for, and what was left for later. Then offer: "Want to say it back in
your own words? I'll fill any gaps." Remind me to switch back to my own branch.

Rules: one station per message, then wait. Plain words first; explain each term the first time.
Only touch my local Docker Compose stack. Never commit, push, review, approve or merge.
```
