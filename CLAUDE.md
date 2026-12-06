@AGENTS.md

## Claude Code specifics

- Use the OpenSpec skills in `.claude/skills/` (start with `openspec`) for any spec work.
  Don't hand-write change folders that the skills can scaffold.
- Before planning a change, run `openspec instructions create --json` to load the project
  context and rules from `openspec/config.yaml`.
- Work in pull requests of about 200–400 changed lines. After opening one, stop so a human can
  review it before the next starts.
- Never add yourself as an author, co-author or contributor anywhere: commits, PRs, issues,
  comments or docs.
- Write module code only for the trainee you are pairing with. Every other module is written
  by its owner, so suggest and review instead.
- Ask the product owner (via the user) about business ambiguities. Never fill gaps with
  invented insurance rules.
