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
- `next` hands over to another step by id. A wrong id fails loudly in development.
- Put your step, its service and its tests in your own feature folder (`features/identity/`,
  `features/documents/`). Only `app.config.ts` is shared.
- Identity always comes from the server session, never from what the customer typed.

## Step ids

| Id | Owner | Status |
|---|---|---|
| `welcome` | T2 | Done. Hands over to `sign-in` once it exists |
| `sign-in` | T1 | To do |
| `incident` | T2 | To do |
| `documents` | T3 | To do |

## Not in the shell yet

- Inline forms and cards inside the chat (sign-in fields, policy cards, the summary card).
  The first step that needs one adds it to the shell, with the shell owner reviewing.
- The desktop layout with the explanation beside the chat, and the car illustration.
