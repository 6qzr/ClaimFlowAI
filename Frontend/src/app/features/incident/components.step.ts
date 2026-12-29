import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { CurrentDraft } from './current-draft';
import { Category, Coverage, IncidentApi } from './incident-api';

const DONE = "That's all";
const START_OVER = 'Start over';
const OTHER = 'other_uncertain';

// T2's step after the summary: what was damaged (BR-INC-04). The customer taps one category at
// a time; each tap is saved to the draft (BR-INC-01), then "That's all" moves on. Every category
// is offered, so the customer can say what really happened. After "That's all" they are warned
// once about anything the policy may not cover, and can still send it (BR-COV-06).
// BR-INC-08: before the first choice, the AI may suggest categories from the description. They
// are listed first and named in a message, but nothing is added until the customer taps it.
export class ComponentsStep implements ChatStep {
  readonly id = 'components';

  private categories: Category[] = [];
  private chosen: string[] = [];
  private suggested: string[] = [];

  constructor(
    private readonly api: IncidentApi = inject(IncidentApi),
    private readonly current: CurrentDraft = inject(CurrentDraft),
  ) {}

  async start(): Promise<ChatReply> {
    this.categories = await this.api.listCategories();
    // A resumed report shows what was already chosen.
    this.chosen = this.current.components.filter((code) => this.categories.some((c) => c.code === code));
    // Only for a fresh choice: a resumed report already says what the customer chose.
    this.suggested = this.chosen.length ? [] : await this.suggestions();
    return {
      messages: [
        ...(this.suggested.length
          ? [`From what you told me, it may be: ${this.names(this.suggested)}. Tap each one that applies.`]
          : []),
        'What was damaged? Choose everything that applies, one at a time.',
        ...(this.chosen.length ? [`So far: ${this.names(this.chosen)}.`] : []),
      ],
      quickReplies: this.choices(),
      equalReplies: true,
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const answer = text.trim().toLowerCase();
    if (answer === START_OVER.toLowerCase()) {
      this.chosen = [];
      return { messages: ['No problem. What was damaged?'], quickReplies: this.choices(), equalReplies: true };
    }

    if (answer === DONE.toLowerCase()) {
      if (this.chosen.length === 0) {
        return { messages: ['Choose at least one thing that was damaged.'], quickReplies: this.choices(), equalReplies: true };
      }
      await this.api.addMessage(this.current.id, text);
      return {
        messages: [
          `Thanks. Your report covers: ${this.names(this.chosen)}.`,
          ...this.coverageWarning(await this.coverage()),
          // BR-COV-03: "Other / uncertain" always goes to a person.
          ...(this.chosen.includes(OTHER) ? ["Someone from our team will look at the part you weren't sure about."] : []),
        ],
        // T3's step lists the documents these components need.
        next: 'documents',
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

  // Advice only, so the AI being down, slow or wrong must not stop the report: no suggestions.
  // Only categories still offered are kept, in the AI's order.
  private async suggestions(): Promise<string[]> {
    try {
      const answer = await this.api.suggestComponents(this.current.id);
      return answer.suggestions
        .map((s) => s.code)
        .filter((code) => code !== OTHER && this.categories.some((c) => c.code === code));
    } catch {
      return [];
    }
  }

  // Only a warning, so a failed check must not stop the report: it is skipped.
  private async coverage(): Promise<Coverage | null> {
    try {
      return await this.api.coverage(this.current.id);
    } catch {
      return null;
    }
  }

  private coverageWarning(coverage: Coverage | null): string[] {
    if (!coverage?.productCode || coverage.notCovered.length === 0) {
      return [];
    }
    const product = coverage.productCode.charAt(0).toUpperCase() + coverage.productCode.slice(1);
    return [
      `Your ${product} policy may not cover: ${this.names(coverage.notCovered)}. ` +
        'You can still include it: someone from our team will check your cover.',
    ];
  }

  // The categories not chosen yet (the AI's suggestions first), then the ways to finish.
  private choices(): string[] {
    const rank = (code: string) => (this.suggested.includes(code) ? this.suggested.indexOf(code) : this.suggested.length);
    const left = this.categories
      .filter((c) => !this.chosen.includes(c.code))
      .map((c, i) => ({ c, i }))
      .sort((a, b) => rank(a.c.code) - rank(b.c.code) || a.i - b.i)
      .map(({ c }) => c.name);
    return this.chosen.length ? [...left, DONE, START_OVER] : left;
  }

  private names(codes: string[]): string {
    return codes.map((code) => this.categories.find((c) => c.code === code)?.name ?? code).join(', ');
  }
}
