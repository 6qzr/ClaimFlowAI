# ClaimFlow web app (Angular)

The shell from `add-platform-foundation` design D8:

| Path | What | Owner |
|---|---|---|
| `/` | Customer chat: the shared chat frame (`src/app/customer`, `src/app/core/chat`) | Shell; steps by T1, T2, T3 |
| `/staff/login` | Separate staff sign-in | Shell (real sign-in with task 2.7) |
| `/staff/supervisor`, `/staff/department` | Supervisor queue, department worklist | T4 |
| `/staff/admin`, `/staff/management` | Administration, management reports | T5 |

**Adding a chat step (T1, T2, T3):** implement `ChatStep` from `core/chat/chat-step.ts` in your
own folder and register it in `app.config.ts` with `provideChatStep(...)`. A step answers with
messages, optional quick replies and, to hand over, `next: '<step id>'`.

**Replacing a dashboard (T4, T5):** point your route's `loadComponent` in `app.routes.ts` at
your own component; keep its `canMatch` guard.

The look and the component library are not chosen yet: the team agrees them as the shared UI
conventions on Day 5. The shell's styling is a placeholder.

## Run (from `src/web`)

```
npm ci
npx ng test --watch=false   # 4 tests
npx ng serve                # http://localhost:4200
```

In development (`ng serve`), the staff login offers a password-free development sign-in per
role. The production build (`ng build`, and the Docker image) hides it.
