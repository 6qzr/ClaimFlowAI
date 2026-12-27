import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { CurrentDraft } from './current-draft';
import { DraftToResume } from './draft-to-resume';
import { Draft, FactName, IncidentApi, PossibleDuplicate, Vehicle } from './incident-api';
import { formatDate, resolveIncidentDate, todayInMuscat } from './incident-date';

type Question = 'description' | 'date' | 'confirm-date' | 'car' | 'location' | 'summary' | 'done';

const QUESTIONS: Record<'description' | 'date' | 'location', ChatReply> = {
  description: { messages: ['What happened? Tell me in your own words.'] },
  // Neither day is more likely, so neither button looks recommended.
  date: { messages: ['When did it happen?'], quickReplies: ['Today', 'Yesterday'], equalReplies: true },
  location: { messages: ['Where did it happen? A street, a car park or a landmark is enough.'] },
};

// The order the questions are asked in, and the question for each fact.
const FACT_ORDER: [FactName, 'description' | 'date' | 'location'][] = [
  ['description', 'description'],
  ['incident_date', 'date'],
  ['location', 'location'],
];

const POLICY_CHECK =
  "I couldn't confirm that your policy was active on that date. You can carry on: someone from our team will check your cover.";

// BR-INC-05: the customer's own open claims on the same car within 2 days. One message, or none.
function duplicateAlert(duplicates: PossibleDuplicate[]): string[] {
  if (duplicates.length === 0) {
    return [];
  }
  const lines = duplicates.map((d) => {
    const which = d.reference ? `report ${d.reference}` : 'a report you have not sent yet';
    return `- ${formatDate(d.incidentDate)}, ${which}${d.description ? `: "${d.description}"` : ''}`;
  });
  return [
    'You already have an open report for this car around that date:\n' +
      lines.join('\n') +
      '\nIf it is the same incident, there is no need to report it again. If not, carry on.',
  ];
}

const LOOKS_RIGHT = 'Looks right';
const CHANGES: Record<string, 'description' | 'date' | 'location'> = {
  'Change what happened': 'description',
  'Change the date': 'date',
  'Change the place': 'location',
};
// Only offered when the customer has more than one car.
const CHANGE_CAR = 'Change the car';

// How a car is shown on a button and in the summary, e.g. "Toyota Camry (1001 A)".
function carName(car: Vehicle): string {
  return `${car.make} ${car.model} (${car.plateNumber})`;
}

// T2's step: one question at a time for the three facts BR-INC-06 needs (what happened, when,
// where), then a summary the customer can change before going on. Every answer is saved to the
// draft as soon as it is given (BR-INC-01). The date is confirmed before it is saved (BR-INC-02).
// The step's position only moves after the API calls succeed, so "Try again" repeats the same question.
export class IncidentStep implements ChatStep {
  readonly id = 'incident';

  private draftId = '';
  private asking: Question = 'description';
  // True while the customer changes one answer from the summary: afterwards, back to the summary.
  private editing = false;
  private pendingDate = '';
  private answers: Partial<Record<FactName, string>> = {};
  // Reports the duplicate alert already mentioned, so changing the date doesn't repeat them.
  private alerted = new Set<string>();
  // The cars the customer may see (loaded once), and the one this report is about.
  private cars: Vehicle[] | null = null;
  private vehicleId: string | null = null;

  constructor(
    private readonly api: IncidentApi = inject(IncidentApi),
    private readonly now: () => Date = () => new Date(),
    private readonly toResume: DraftToResume = inject(DraftToResume),
    private readonly current: CurrentDraft = inject(CurrentDraft),
  ) {}

  async start(): Promise<ChatReply> {
    const resumeId = this.toResume.take();
    let draft: Draft;
    try {
      draft = resumeId ? await this.api.getDraft(resumeId) : await this.api.createDraft();
    } catch (error) {
      // Expired (30 days, BR-INC-01) between the list and the choice: show the list again.
      if (resumeId && error instanceof HttpErrorResponse && error.status === 404) {
        return { messages: ["I couldn't open that report. It may have expired."], next: 'resume' };
      }
      throw error;
    }

    // The app keeps one instance of each step, so every report starts from nothing.
    this.draftId = draft.id;
    this.current.set(draft.id, draft.components ?? []);
    this.asking = 'description';
    this.editing = false;
    this.pendingDate = '';
    this.answers = {};
    this.alerted = new Set();
    this.cars = null;
    this.vehicleId = draft.vehicleId ?? null;
    if (this.vehicleId) {
      await this.loadCars(); // for the summary line
    }

    return resumeId ? this.resume(draft) : {
      messages: [
        "Let's record what happened. I'll ask three short questions, then show you a summary you can change.",
        ...QUESTIONS.description.messages,
      ],
    };
  }

  async handle(text: string): Promise<ChatReply> {
    switch (this.asking) {
      case 'description':
        await this.save(text, 'description', text);
        return this.answered('description', text);

      case 'date':
        return this.readDate(text);

      case 'confirm-date':
        if (['yes', 'نعم'].includes(text.trim().toLowerCase())) {
          const draft = await this.save(text, 'incident_date', this.pendingDate);
          this.answers.incident_date = this.pendingDate;
          return this.vehicleId ? this.afterDate(draft) : this.chooseCar(draft);
        }
        await this.save(text);
        return this.ask('date');

      case 'car':
        return this.readCar(text);

      case 'location':
        await this.save(text, 'location', text);
        return this.answered('location', text);

      case 'summary':
        return this.chooseFromSummary(text);

      case 'done':
        await this.save(text);
        return { messages: ["Your report is saved. The next part isn't connected yet."] };
    }
  }

  // Picks up where the customer stopped: the answers already saved, then the first missing one.
  // Only Confirmed facts count; a fact the AI suggests later must be confirmed first.
  private resume(draft: Draft): ChatReply {
    for (const fact of draft.facts) {
      if (fact.state === 'Confirmed' && fact.value) {
        this.answers[fact.name] = fact.value;
      }
    }
    const missing = FACT_ORDER.find(([fact]) => !this.answers[fact]);
    if (!missing) {
      const summary = this.summary();
      return { ...summary, messages: ['Welcome back.', ...summary.messages] };
    }

    const known = FACT_ORDER.filter(([fact]) => this.answers[fact]).map(([fact]) => this.line(fact));
    const question = this.ask(missing[1]);
    return {
      messages: [
        "Welcome back. Let's carry on with your report.",
        ...(known.length ? ['So far:\n' + known.join('\n')] : []),
        ...question.messages,
      ],
      quickReplies: question.quickReplies,
      equalReplies: question.equalReplies,
    };
  }

  private async readDate(text: string): Promise<ChatReply> {
    const date = resolveIncidentDate(text, todayInMuscat(this.now()));
    await this.save(text);
    if (!date) {
      return {
        messages: ["I couldn't read that date. Choose an option, or type it like 20/12/2026."],
        quickReplies: QUESTIONS.date.quickReplies,
        equalReplies: true,
      };
    }
    if (date > todayInMuscat(this.now())) {
      // BR-INC-09: an incident can't have happened after today. The API refuses it too.
      return {
        messages: [`${formatDate(date)} is after today. When did it happen?`],
        quickReplies: QUESTIONS.date.quickReplies,
        equalReplies: true,
      };
    }
    this.pendingDate = date;
    this.asking = 'confirm-date';
    return { messages: [`So it happened on ${formatDate(date)}. Is that right?`], quickReplies: ['Yes', 'No, change it'] };
  }

  // Which car it was, asked once the date is known: the policy that applies depends on both
  // (BR-POL-02). One car needs no question, and no cars (or a failed list) means carry on.
  private async chooseCar(draft: Draft | undefined): Promise<ChatReply> {
    const cars = await this.loadCars();
    if (cars.length === 1) {
      const chosen = await this.api.setVehicle(this.draftId, cars[0].id);
      this.vehicleId = cars[0].id;
      return this.afterDate(chosen, [`This is about your ${carName(cars[0])}.`]);
    }
    if (cars.length === 0) {
      return this.afterDate(draft);
    }
    return this.askCar();
  }

  private askCar(): ChatReply {
    this.asking = 'car';
    return { messages: ['Which car was it?'], quickReplies: this.cars!.map(carName), equalReplies: true };
  }

  private async readCar(text: string): Promise<ChatReply> {
    const car = this.cars!.find((c) => carName(c).toLowerCase() === text.trim().toLowerCase());
    if (!car) {
      await this.save(text);
      return { ...this.askCar(), messages: ['Please choose one of the cars below.'] };
    }
    const draft = await this.api.setVehicle(this.draftId, car.id);
    await this.save(text);
    this.vehicleId = car.id;
    return this.afterDate(draft);
  }

  // After the date (and car) are known: the warnings, then the next question or the summary.
  // BR-POL-03, BR-POL-05 and BR-INC-05: tell the customer, but let them carry on. A person decides.
  // At most one warning message, and never the same report twice, so warnings stay worth reading.
  private async afterDate(draft: Draft | undefined, intro: string[] = []): Promise<ChatReply> {
    const next = this.answered('incident_date', this.answers.incident_date!);
    const duplicates = (await this.possibleDuplicates()).filter((d) => !this.alerted.has(d.id));
    duplicates.forEach((d) => this.alerted.add(d.id));
    const warnings = [...(draft?.policyFlag ? [POLICY_CHECK] : []), ...duplicateAlert(duplicates)];
    return {
      ...next,
      messages: [...intro, ...(warnings.length ? [warnings.join('\n\n')] : []), ...next.messages],
    };
  }

  // T1's list of cars, loaded once. A failed list means no question, not a stuck report.
  private async loadCars(): Promise<Vehicle[]> {
    if (this.cars === null) {
      try {
        this.cars = await this.api.listVehicles();
      } catch {
        return [];
      }
    }
    return this.cars;
  }

  private async chooseFromSummary(text: string): Promise<ChatReply> {
    await this.save(text);
    if (text === LOOKS_RIGHT) {
      this.asking = 'done';
      // The components step (#118) asks what was damaged.
      return { messages: [], next: 'components' };
    }
    if (text === CHANGE_CAR && (this.cars?.length ?? 0) > 1) {
      this.editing = true;
      return this.askCar();
    }
    const change = CHANGES[text];
    if (!change) {
      return { messages: ['Please choose one of the options below.'], quickReplies: this.summaryChoices() };
    }
    this.editing = true;
    return this.ask(change);
  }

  // The alert only advises, so a failed check must not stop the report: it is skipped.
  private async possibleDuplicates(): Promise<PossibleDuplicate[]> {
    try {
      return await this.api.possibleDuplicates(this.draftId);
    } catch {
      return [];
    }
  }

  // Saves the fact (when the answer is one) and the customer's words. The fact goes first:
  // saving it twice on a retry changes nothing, while the message is only added once both work.
  // Returns the draft as the fact left it, so the step can read what the server worked out.
  private async save(text: string, fact?: FactName, value?: string): Promise<Draft | undefined> {
    let draft: Draft | undefined;
    if (fact && value !== undefined) {
      draft = await this.api.setFact(this.draftId, fact, value.trim());
    }
    await this.api.addMessage(this.draftId, text);
    return draft;
  }

  private answered(fact: FactName, value: string): ChatReply {
    this.answers[fact] = value.trim();
    if (this.editing) {
      this.editing = false;
      return this.summary();
    }
    if (fact === 'description') {
      return this.ask('date');
    }
    if (fact === 'incident_date') {
      return this.ask('location');
    }
    return this.summary();
  }

  private ask(question: 'description' | 'date' | 'location'): ChatReply {
    this.asking = question;
    return QUESTIONS[question];
  }

  private summary(): ChatReply {
    this.asking = 'summary';
    return {
      messages: [
        "Here's your report so far:\n" + [...FACT_ORDER.map(([fact]) => this.line(fact)), ...this.carLine()].join('\n'),
        'Is this right?',
      ],
      quickReplies: this.summaryChoices(),
    };
  }

  private line(fact: FactName): string {
    const value = this.answers[fact]!;
    switch (fact) {
      case 'description':
        return `What happened: ${value}`;
      case 'incident_date':
        return `When: ${formatDate(value)}`;
      case 'location':
        return `Where: ${value}`;
    }
  }

  private carLine(): string[] {
    const car = this.cars?.find((c) => c.id === this.vehicleId);
    return car ? [`Car: ${carName(car)}`] : [];
  }

  private summaryChoices(): string[] {
    return [LOOKS_RIGHT, ...Object.keys(CHANGES), ...((this.cars?.length ?? 0) > 1 ? [CHANGE_CAR] : [])];
  }
}
