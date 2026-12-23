import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { DraftToResume } from './draft-to-resume';
import { DraftSummary, IncidentApi } from './incident-api';
import { formatDay } from './incident-date';

const NEW_REPORT = 'Start a new report';

// "Continue my report": lists the customer's open drafts (BR-INC-01: saved for 30 days) as
// buttons, then hands the chosen one to the incident step, which carries on where they stopped.
export class ResumeStep implements ChatStep {
  readonly id = 'resume';

  // Button text -> draft id, for the list shown last.
  private choices = new Map<string, string>();

  constructor(
    private readonly api: IncidentApi = inject(IncidentApi),
    private readonly toResume: DraftToResume = inject(DraftToResume),
  ) {}

  async start(): Promise<ChatReply> {
    const drafts = await this.api.listDrafts();
    this.choices = new Map();
    for (const draft of drafts) {
      this.choices.set(this.uniqueLabel(draft), draft.id);
    }

    if (drafts.length === 0) {
      return { messages: ["You don't have a report in progress."], quickReplies: [NEW_REPORT] };
    }
    return {
      messages: [
        drafts.length === 1
          ? 'You have one report in progress. Choose it to carry on.'
          : `You have ${drafts.length} reports in progress, the most recent first. Which one would you like to continue?`,
      ],
      quickReplies: this.buttons(),
      equalReplies: true,
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const answer = text.trim().toLowerCase();
    if (answer === NEW_REPORT.toLowerCase()) {
      this.toResume.choose(null);
      return { messages: [], next: 'incident' };
    }
    const chosen = [...this.choices].find(([label]) => label.toLowerCase() === answer);
    if (!chosen) {
      return { messages: ['Please choose one of the reports below, or start a new one.'], quickReplies: this.buttons(), equalReplies: true };
    }
    this.toResume.choose(chosen[1]);
    return { messages: [], next: 'incident' };
  }

  private buttons(): string[] {
    return [...this.choices.keys(), NEW_REPORT];
  }

  // "Mon 21 Dec: A car hit mine while it was…". Two drafts with the same text get a number,
  // because the button text is how the choice comes back.
  private uniqueLabel(draft: DraftSummary): string {
    const text = draft.description ?? 'No details yet';
    const short = text.length > 40 ? text.slice(0, 40).trimEnd() + '…' : text;
    const label = `${formatDay(draft.lastActivityAt)}: ${short}`;
    let unique = label;
    for (let n = 2; this.choices.has(unique); n++) {
      unique = `${label} (${n})`;
    }
    return unique;
  }
}
