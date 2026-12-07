# ClaimFlow web app (Angular)

The shell from `add-platform-foundation` design D8. Customers land on the chat at `/`: the
shared chat frame in `src/app/customer` and `src/app/core/chat`. The staff area follows in
the next PR.

**Adding a chat step (T1, T2, T3):** implement `ChatStep` from `core/chat/chat-step.ts` in your
own folder and register it in `app.config.ts` with `provideChatStep(...)`. A step answers with
messages, optional quick replies and, to hand over, `next: '<step id>'`.

The look and the component library are not chosen yet: the team agrees them as the shared UI
conventions on Day 5. The shell's styling is a placeholder.

## Run (from `src/web`)

```
npm ci
npx ng test --watch=false
npx ng serve                # http://localhost:4200
```
