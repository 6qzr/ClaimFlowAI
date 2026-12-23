import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { CurrentDraft } from './current-draft';
import { Category, IncidentApi } from './incident-api';

const DONE = "That's all";
const START_OVER = 'Start over';
const OTHER = 'other_uncertain';

// T2's step after the summary: what was damaged (BR-INC-04). The customer taps one category at
// a time; each tap is saved to the draft (BR-INC-01), then "That's all" moves on. Every category
// is offered: what the policy covers is checked later and never blocks the report (BR-COV-04).
export class ComponentsStep implements ChatStep {
  readonly id = 'components';

  private categories: Category[] = [];
  private chosen: string[] = [];
  private finished = false;

  constructor(
    private readonly api: IncidentApi = inject(IncidentApi),
    private readonly current: CurrentDraft = inject(CurrentDraft),
  ) {}

  async start(): Promise<ChatReply> {
    this.categories = await this.api.listCategories();
    // A resumed report shows what was already chosen.
    this.chosen = this.current.components.filter((code) => this.categories.some((c) => c.code === code));
    this.finished = false;
    return {
      messages: [
        'What was damaged? Choose everything that applies, one at a time.',
        ...(this.chosen.length ? [`So far: ${this.names(this.chosen)}.`] : []),
      ],
      quickReplies: this.choices(),
      equalReplies: true,
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const answer = text.trim().toLowerCase();
    if (this.finished) {
      await this.api.addMessage(this.current.id, text);
      return { messages: ["Your report is saved. The next part isn't connected yet."] };
    }

    if (answer === START_OVER.toLowerCase()) {
      this.chosen = [];
      return { messages: ['No problem. What was damaged?'], quickReplies: this.choices(), equalReplies: true };
    }

    if (answer === DONE.toLowerCase()) {
      if (this.chosen.length === 0) {
        return { messages: ['Choose at least one thing that was damaged.'], quickReplies: this.choices(), equalReplies: true };
      }
      await this.api.addMessage(this.current.id, text);
      this.finished = true;
      return {
        messages: [
          `Thanks. Your report covers: ${this.names(this.chosen)}.`,
          // BR-COV-03: "Other / uncertain" always goes to a person.
          ...(this.chosen.includes(OTHER) ? ["Someone from our team will look at the part you weren't sure about."] : []),
          "Next you'll add photos and documents, but that part isn't connected yet.",
        ],
      };
    }

    const category = this.categories.find((c) => c.name.toLowerCase() === answer);
    if (!category || this.chosen.includes(category.code)) {
      return { messages: ['Please choose one of the options below.'], quickReplies: this.choices(), equalReplies: true };
    }

    // Saved before it counts, so "Try again" repeats the same tap if the API fails.
    const list = [...this.chosen, category.code];
    await this.api.setComponents(this.current.id, list);
    await this.api.addMessage(this.current.id, text);
    this.chosen = list;
    this.current.components = list;
    return { messages: [`Added: ${category.name}. Anything else?`], quickReplies: this.choices(), equalReplies: true };
  }

  // The categories not chosen yet, then the ways to finish.
  private choices(): string[] {
    const left = this.categories.filter((c) => !this.chosen.includes(c.code)).map((c) => c.name);
    return this.chosen.length ? [...left, DONE, START_OVER] : left;
  }

  private names(codes: string[]): string {
    return codes.map((code) => this.categories.find((c) => c.code === code)?.name ?? code).join(', ');
  }
}
