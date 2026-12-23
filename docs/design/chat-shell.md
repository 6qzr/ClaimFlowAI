# Customer chat: how steps plug in

Owner: T2 (shell). Steps: T1 (sign-in), T2 (incident), T3 (documents).

The customer's landing page (`/`) is one chat. Sign-in, the incident and the documents all
happen as steps in that chat (trainer requirement, 7 Dec). Staff use their own login and
dashboards, which are not linked from the chat.

Design: the team's agreed canvas (customer chat, desktop landing, staff screens).

## Decisions (21 Dec)

| Decision | Where it lands |
|---|---|
| T2 builds the shared chat shell | `Frontend/src/app/features/chat/` |
| The design's look is the shared style for every screen | CSS variables in `Frontend/src/styles.css` |
| Drafts store the policy they are for | T2 backend PR (policy id on the draft) |
| The landing shows "If anyone is hurt, call 9999 first." | Chat page intro |

## Writing a step

A step is a class with an id and two methods:

```ts
export class SignInStep implements ChatStep {
  readonly id = 'sign-in';
  private readonly api = inject(IdentityService);

  async start(): Promise<ChatReply> {
    return {
      messages: ['First I need to check who you are. How would you like to sign in?'],
      quickReplies: ['Mobile and licence number', 'Policy number only'],
    };
  }

  async handle(text: string): Promise<ChatReply> {
    // Call your API here. Throw if it fails: the chat shows "Not sent" with "Try again".
    return { messages: ['...'], next: 'incident' };
  }
}
```

Register it in `app.config.ts`:

```ts
provideChatStep(() => new SignInStep()),
```

- `start()` runs when your step takes over; `handle()` runs for each customer message.
- A quick reply sends its text as the customer's message, so typing the same words works too.
- `attach: true` shows an "Attach file" button. The file goes to the step's `handleFile(file)`,
  and "Try again" sends the same file again.
- `next` hands over to another step by id. A wrong id fails loudly in development.
- Put your step, its service and its tests in your own feature folder (`features/identity/`,
  `features/documents/`). Only `app.config.ts` is shared.
- Identity always comes from the server session, never from what the customer typed.

## Step ids

| Id | Owner | Status |
|---|---|---|
| `welcome` | T2 | Done. A signed-in customer goes straight to their choice; others go to `sign-in` first |
| `sign-in` | T1 | Done: Option A (mobile + licence) or B (policy number), then the 6-digit code; calls `CustomerSession.signIn(token)` and goes on to the welcome choice (`AfterSignIn`) |
| `policies` | T1 | Done: "Ask about my policy" lists the policies the session may see |
| `incident` | T2 | Done: what happened, when (confirmed, BR-INC-02), where, then a summary to change |
| `resume` | T2 | Done: "Continue my report" lists open drafts; the chosen one continues at its first missing answer |
| `components` | T2 | Done: after the summary, the customer taps what was damaged, one category at a time; each tap is saved |
| `documents` | T3 | Done: one checklist for the components; the customer attaches each file and sees the result of the check (`t3-document-upload.md`) |

## Passing data between steps

`ChatReply.next` is only a step id. When one step needs to tell the next one something, the
two share a small root service. Example: `resume` puts the chosen draft in `DraftToResume`, and
`incident` takes it in `start()`. `take()` empties it, so the next "Report an incident" starts a
new draft.

## Signed-in API calls

`core/customer-session.ts` keeps the token from T1's sign-in, and `core/auth.interceptor.ts`
adds `Authorization: Bearer <token>` to every call to our API (never to other sites). A step's
service just uses `HttpClient`; it never handles the token itself.

Until T1's sign-in step is in the chat, development can start signed in:

1. Sign in with the T1 requests in `Backend/ClaimFlow.Api/ClaimFlow.Api.http` and copy the `token`.
2. Open `http://localhost:4200/?token=<token>`. This only works in development builds.

## Not in the shell yet

- Showing the earlier conversation when a draft is continued. The step shows what was saved
  ("So far: ...") instead; replaying old messages would need a way to add past messages.

- Inline forms and cards inside the chat (sign-in fields, policy cards). The incident summary
  is a text message with quick replies for now; a card version can replace it later.
  The first step that needs one adds it to the shell, with the shell owner reviewing.
- The desktop layout with the explanation beside the chat, and the car illustration.
