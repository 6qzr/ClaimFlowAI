import { HttpErrorResponse } from '@angular/common/http';
import { CurrentDraft } from './current-draft';
import { DraftToResume } from './draft-to-resume';
import { Draft, FactName, IncidentApi, PossibleDuplicate, Vehicle } from './incident-api';
import { IncidentStep } from './incident.step';

// Records what the step saves, and can fail like a real API.
class FakeApi {
  facts: Partial<Record<FactName, string>> = {};
  messages: string[] = [];
  down = false;
  created = 0;
  // Drafts that getDraft() can load, by id. A missing id answers 404, like the API.
  saved: Record<string, Draft> = {};
  private readonly draft: Draft = { id: 'd1', status: 'Draft', policyId: null, facts: [] };

  async getDraft(id: string): Promise<Draft> {
    if (this.down) throw new Error('API down');
    if (!this.saved[id]) throw new HttpErrorResponse({ status: 404 });
    return this.saved[id];
  }

  async createDraft(): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.created++;
    return this.draft;
  }
  async addMessage(_id: string, text: string): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.messages.push(text);
    return this.draft;
  }
  // What the server would work out for the policy on the incident date.
  policyFlag: string | null = null;

  async setFact(_id: string, name: FactName, value: string): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.facts[name] = value;
    return { ...this.draft, policyFlag: this.policyFlag };
  }

  // What the server would find as possible duplicates (BR-INC-05); null makes the check fail.
  duplicates: PossibleDuplicate[] | null = [];

  // T1's cars for this customer, and the car the step chose.
  cars: Vehicle[] = [];
  vehicle: string | null = null;

  async listVehicles(): Promise<Vehicle[]> {
    return this.cars;
  }
  async setVehicle(_id: string, vehicleId: string): Promise<Draft> {
    this.vehicle = vehicleId;
    return { ...this.draft, vehicleId, policyFlag: this.policyFlag };
  }

  async possibleDuplicates(): Promise<PossibleDuplicate[]> {
    if (this.duplicates === null) throw new Error('check failed');
    return this.duplicates;
  }
}

describe('IncidentStep', () => {
  // 10:00 in Muscat on Monday 21 December 2026.
  const now = () => new Date('2026-12-21T06:00:00Z');
  let api: FakeApi;
  let step: IncidentStep;
  let toResume: DraftToResume;
  let current: CurrentDraft;

  beforeEach(async () => {
    api = new FakeApi();
    toResume = new DraftToResume();
    current = new CurrentDraft();
    step = new IncidentStep(api as unknown as IncidentApi, now, toResume, current);
  });

  function savedDraft(facts: Partial<Record<FactName, string>>, state = 'Confirmed'): Draft {
    return {
      id: 'd7',
      status: 'Draft',
      policyId: null,
      facts: (Object.keys(facts) as FactName[]).map((name) => ({ name, value: facts[name]!, state })),
    };
  }

  async function answerAll(): Promise<string[]> {
    await step.start();
    await step.handle('A car hit mine while it was parked');
    await step.handle('Yesterday');
    await step.handle('Yes');
    return (await step.handle('City Centre Muscat')).messages;
  }

  it('starts a draft and asks what happened', async () => {
    const reply = await step.start();

    expect(reply.messages.at(-1)).toBe('What happened? Tell me in your own words.');
  });

  it('asks one question at a time and saves each answer', async () => {
    const summary = await answerAll();

    expect(api.facts).toEqual({
      description: 'A car hit mine while it was parked',
      incident_date: '2026-12-20',
      location: 'City Centre Muscat',
    });
    expect(api.messages).toEqual(['A car hit mine while it was parked', 'Yesterday', 'Yes', 'City Centre Muscat']);
    expect(summary[0]).toContain('When: Sunday, 20 December 2026');
  });

  it('starts a new report from nothing, even if the last one stopped half way', async () => {
    await answerAll();
    await step.handle('Change the date');

    await step.start();
    const next = await step.handle('My windscreen cracked');

    expect(next.messages[0]).toBe('When did it happen?');
  });

  it('continues a chosen draft at the first missing answer', async () => {
    api.saved['d7'] = savedDraft({ description: 'A car hit mine' });
    toResume.choose('d7');

    const reply = await step.start();

    expect(api.created).toBe(0);
    expect(reply.messages).toEqual([
      "Welcome back. Let's carry on with your report.",
      'So far:\nWhat happened: A car hit mine',
      'When did it happen?',
    ]);
    expect(reply.quickReplies).toEqual(['Today', 'Yesterday']);

    await step.handle('Yesterday');
    await step.handle('Yes');
    const summary = await step.handle('Muttrah');
    expect(summary.messages[0]).toContain('What happened: A car hit mine');
    expect(api.facts).toEqual({ incident_date: '2026-12-20', location: 'Muttrah' });
  });

  it('shows the summary when the chosen draft already has every answer', async () => {
    api.saved['d7'] = savedDraft({ description: 'A car hit mine', incident_date: '2026-12-20', location: 'Muttrah' });
    toResume.choose('d7');

    const reply = await step.start();

    expect(reply.messages[0]).toBe('Welcome back.');
    expect(reply.messages[1]).toContain('When: Sunday, 20 December 2026');
    expect(reply.quickReplies?.[0]).toBe('Looks right');
  });

  it('asks again for answers that were never confirmed', async () => {
    api.saved['d7'] = savedDraft({ description: 'A guess' }, 'Unknown');
    toResume.choose('d7');

    const reply = await step.start();

    expect(reply.messages).toEqual(["Welcome back. Let's carry on with your report.", 'What happened? Tell me in your own words.']);
  });

  it('starts a new draft next time, once the chosen one has been opened', async () => {
    api.saved['d7'] = savedDraft({ description: 'A car hit mine' });
    toResume.choose('d7');
    await step.start();

    await step.start();

    expect(api.created).toBe(1);
  });

  it('goes back to the list when the chosen draft has expired', async () => {
    toResume.choose('gone');

    const reply = await step.start();

    expect(reply.messages[0]).toContain('may have expired');
    expect(reply.next).toBe('resume');
  });

  it('refuses a date after today and asks again (BR-INC-09)', async () => {
    await step.start();
    await step.handle('A car hit mine');

    const reply = await step.handle('22/12/2026');

    expect(reply.messages[0]).toBe('Tuesday, 22 December 2026 is after today. When did it happen?');
    expect(api.facts.incident_date).toBeUndefined();
  });

  it('tells the customer when a person will check the policy, and carries on', async () => {
    api.policyFlag = 'no active policy on incident date';
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');

    const reply = await step.handle('Yes');

    expect(reply.messages[0]).toContain('someone from our team will check your cover');
    expect(reply.messages.at(-1)).toContain('Where did it happen?');
  });

  it('says nothing about the policy when it was in force', async () => {
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');

    const reply = await step.handle('Yes');

    expect(reply.messages).toEqual(['Where did it happen? A street, a car park or a landmark is enough.']);
  });

  it('warns about an open report on the same car around that date, and carries on (BR-INC-05)', async () => {
    api.duplicates = [
      { id: 'c1', status: 'Received', reference: 'AMN-2026-000001', incidentDate: '2026-12-19', description: 'Rear bumper hit' },
      { id: 'c2', status: 'Draft', reference: null, incidentDate: '2026-12-21', description: null },
    ];
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');

    const reply = await step.handle('Yes');

    expect(reply.messages[0]).toContain('You already have an open report for this car');
    expect(reply.messages[0]).toContain('report AMN-2026-000001: "Rear bumper hit"');
    expect(reply.messages[0]).toContain('a report you have not sent yet');
    expect(reply.messages.at(-1)).toContain('Where did it happen?');
  });

  it('mentions the same report only once, even when the date is changed', async () => {
    api.duplicates = [{ id: 'c1', status: 'Draft', reference: null, incidentDate: '2026-12-20', description: null }];
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');
    await step.handle('Yes');
    await step.handle('City Centre Muscat');
    await step.handle('Change the date');
    await step.handle('Today');

    const reply = await step.handle('Yes');

    expect(reply.messages.join(' ')).not.toContain('You already have an open report');
  });

  it('puts the policy and duplicate warnings in one message', async () => {
    api.policyFlag = 'no active policy on incident date';
    api.duplicates = [{ id: 'c1', status: 'Draft', reference: null, incidentDate: '2026-12-20', description: null }];
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');

    const reply = await step.handle('Yes');

    expect(reply.messages).toHaveLength(2);
    expect(reply.messages[0]).toContain('someone from our team will check your cover');
    expect(reply.messages[0]).toContain('You already have an open report');
  });

  describe('which car', () => {
    const camry: Vehicle = { id: 'v1', plateNumber: '1001 A', make: 'Toyota', model: 'Camry' };
    const patrol: Vehicle = { id: 'v2', plateNumber: '1002 A', make: 'Nissan', model: 'Patrol' };

    async function confirmDate(): Promise<void> {
      await step.start();
      await step.handle('A car hit mine');
      await step.handle('Yesterday');
    }

    it('asks which car when the customer has more than one', async () => {
      api.cars = [camry, patrol];
      await confirmDate();

      const asked = await step.handle('Yes');
      expect(asked.messages).toEqual(['Which car was it?']);
      expect(asked.quickReplies).toEqual(['Toyota Camry (1001 A)', 'Nissan Patrol (1002 A)']);
      expect(asked.equalReplies).toBe(true);

      const reply = await step.handle('Nissan Patrol (1002 A)');
      expect(api.vehicle).toBe('v2');
      expect(reply.messages.at(-1)).toContain('Where did it happen?');
    });

    it('asks again for a car that is not in the list', async () => {
      api.cars = [camry, patrol];
      await confirmDate();
      await step.handle('Yes');

      const reply = await step.handle('My bike');

      expect(reply.messages).toEqual(['Please choose one of the cars below.']);
      expect(api.vehicle).toBeNull();
    });

    it('does not ask when there is only one car, but says which it is', async () => {
      api.cars = [camry];
      await confirmDate();

      const reply = await step.handle('Yes');

      expect(api.vehicle).toBe('v1');
      expect(reply.messages[0]).toBe('This is about your Toyota Camry (1001 A).');
      expect(reply.messages.at(-1)).toContain('Where did it happen?');
    });

    it('shows the car in the summary and lets the customer change it', async () => {
      api.cars = [camry, patrol];
      await confirmDate();
      await step.handle('Yes');
      await step.handle('Toyota Camry (1001 A)');
      const summary = await step.handle('City Centre Muscat');
      expect(summary.messages[0]).toContain('Car: Toyota Camry (1001 A)');
      expect(summary.quickReplies).toContain('Change the car');

      await step.handle('Change the car');
      const back = await step.handle('Nissan Patrol (1002 A)');

      expect(api.vehicle).toBe('v2');
      expect(back.messages[0]).toContain('Car: Nissan Patrol (1002 A)');
    });
  });

  it('carries on without a warning when the duplicate check fails', async () => {
    api.duplicates = null;
    await step.start();
    await step.handle('A car hit mine');
    await step.handle('Yesterday');

    const reply = await step.handle('Yes');

    expect(reply.messages).toEqual(['Where did it happen? A street, a car park or a landmark is enough.']);
  });

  it('saves the date only after the customer confirms it (BR-INC-02)', async () => {
    await step.start();
    await step.handle('A car hit mine');

    const confirm = await step.handle('20/12/2026');
    expect(confirm.messages[0]).toBe('So it happened on Sunday, 20 December 2026. Is that right?');
    expect(api.facts.incident_date).toBeUndefined();

    const again = await step.handle('No, change it');
    expect(again.messages[0]).toBe('When did it happen?');
    expect(api.facts.incident_date).toBeUndefined();
  });

  it('asks again instead of guessing when it cannot read the date', async () => {
    await step.start();
    await step.handle('A car hit mine');

    const reply = await step.handle('some time last week');

    expect(reply.messages[0]).toContain("couldn't read that date");
    expect(api.facts.incident_date).toBeUndefined();
  });

  it('lets the customer change one answer from the summary, then shows it again', async () => {
    await answerAll();

    const question = await step.handle('Change the place');
    expect(question.messages[0]).toContain('Where did it happen?');

    const summary = await step.handle('Muscat Grand Mall');
    expect(api.facts.location).toBe('Muscat Grand Mall');
    expect(summary.messages[0]).toContain('Where: Muscat Grand Mall');
    expect(summary.quickReplies?.[0]).toBe('Looks right');
  });

  it('hands the draft to the components step when the summary looks right', async () => {
    await answerAll();

    const reply = await step.handle('Looks right');

    expect(reply.next).toBe('components');
    expect(current.id).toBe('d1');
  });

  it('stays on the same question when saving fails, so "Try again" works', async () => {
    await step.start();
    api.down = true;

    await expect(step.handle('A car hit mine')).rejects.toThrow('API down');

    api.down = false;
    const reply = await step.handle('A car hit mine');
    expect(reply.messages[0]).toBe('When did it happen?');
    expect(api.messages).toEqual(['A car hit mine']);
  });
});
