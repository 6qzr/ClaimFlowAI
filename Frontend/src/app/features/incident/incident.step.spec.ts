import { Draft, FactName, IncidentApi } from './incident-api';
import { IncidentStep } from './incident.step';

// Records what the step saves, and can fail like a real API.
class FakeApi {
  facts: Partial<Record<FactName, string>> = {};
  messages: string[] = [];
  down = false;
  private readonly draft: Draft = { id: 'd1', status: 'Draft', policyId: null, facts: [] };

  async createDraft(): Promise<Draft> {
    if (this.down) throw new Error('API down');
    return this.draft;
  }
  async addMessage(_id: string, text: string): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.messages.push(text);
    return this.draft;
  }
  async setFact(_id: string, name: FactName, value: string): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.facts[name] = value;
    return this.draft;
  }
}

describe('IncidentStep', () => {
  // 10:00 in Muscat on Monday 21 December 2026.
  const now = () => new Date('2026-12-21T06:00:00Z');
  let api: FakeApi;
  let step: IncidentStep;

  beforeEach(async () => {
    api = new FakeApi();
    step = new IncidentStep(api as unknown as IncidentApi, now);
  });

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

  it('finishes when the customer says the summary looks right', async () => {
    await answerAll();

    const reply = await step.handle('Looks right');

    expect(reply.messages[0]).toContain('your report is saved');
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
