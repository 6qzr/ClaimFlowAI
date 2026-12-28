import { CurrentDraft } from './current-draft';
import { Category, ComponentSuggestions, Coverage, Draft, IncidentApi } from './incident-api';
import { ComponentsStep } from './components.step';

// Records what the step saves, and can fail like a real API.
class FakeApi {
  saved: string[][] = [];
  messages: string[] = [];
  down = false;
  categories: Category[] = [
    { code: 'theft', name: 'Theft' },
    { code: 'windscreen', name: 'Windscreen' },
    { code: 'other_uncertain', name: 'Other / uncertain' },
  ];

  async listCategories(): Promise<Category[]> {
    return this.categories;
  }
  async setComponents(_id: string, codes: string[]): Promise<Draft> {
    if (this.down) throw new Error('API down');
    this.saved.push(codes);
    return { id: 'd1', status: 'Draft', policyId: null, facts: [], components: codes };
  }
  async addMessage(_id: string, text: string): Promise<Draft> {
    this.messages.push(text);
    return { id: 'd1', status: 'Draft', policyId: null, facts: [] };
  }
  // The AI's advice (BR-INC-08); null makes the call fail. None by default.
  advice: ComponentSuggestions | null = { available: true, suggestions: [] };
  async suggestComponents(): Promise<ComponentSuggestions> {
    if (this.advice === null) throw new Error('AI call failed');
    return this.advice;
  }
  // What the server would say the policy may not cover; null makes the check fail.
  cover: Coverage | null = { productCode: null, notCovered: [] };
  async coverage(): Promise<Coverage> {
    if (this.cover === null) throw new Error('check failed');
    return this.cover;
  }
}

describe('ComponentsStep', () => {
  let api: FakeApi;
  let current: CurrentDraft;
  let step: ComponentsStep;

  beforeEach(() => {
    api = new FakeApi();
    current = new CurrentDraft();
    current.set('d1');
    step = new ComponentsStep(api as unknown as IncidentApi, current);
  });

  it('offers every category, without the finish buttons until one is chosen', async () => {
    const reply = await step.start();

    expect(reply.messages[0]).toBe('What was damaged? Choose everything that applies, one at a time.');
    expect(reply.quickReplies).toEqual(['Theft', 'Windscreen', 'Other / uncertain']);
    // No category should look like the recommended answer.
    expect(reply.equalReplies).toBe(true);
  });

  it('saves each choice and offers only what is left', async () => {
    await step.start();

    const reply = await step.handle('Windscreen');

    expect(api.saved).toEqual([['windscreen']]);
    expect(reply.messages[0]).toBe('Added: Windscreen. Anything else?');
    expect(reply.quickReplies).toEqual(['Theft', 'Other / uncertain', "That's all", 'Start over']);
  });

  it('sums up the choices and moves on', async () => {
    await step.start();
    await step.handle('windscreen');
    await step.handle('Theft');

    const reply = await step.handle("That's all");

    expect(api.saved.at(-1)).toEqual(['windscreen', 'theft']);
    expect(reply.messages[0]).toBe('Thanks. Your report covers: Windscreen, Theft.');
    expect(reply.next).toBe('documents');
  });

  it('tells the customer a person will look at "Other / uncertain" (BR-COV-03)', async () => {
    await step.start();
    await step.handle('Other / uncertain');

    const reply = await step.handle("That's all");

    expect(reply.messages).toContain("Someone from our team will look at the part you weren't sure about.");
  });

  it('needs at least one choice before moving on (BR-INC-06)', async () => {
    await step.start();
    await step.handle('Windscreen');
    await step.handle('Start over');

    const reply = await step.handle("That's all");

    expect(reply.messages[0]).toBe('Choose at least one thing that was damaged.');
  });

  it('shows what a resumed report already has', async () => {
    current.set('d1', ['theft']);

    const reply = await step.start();

    expect(reply.messages[1]).toBe('So far: Theft.');
    expect(reply.quickReplies?.[0]).toBe('Windscreen');
  });

  it('keeps the choice unsaved when the API fails, so "Try again" repeats it', async () => {
    await step.start();
    api.down = true;

    await expect(step.handle('Theft')).rejects.toThrow('API down');

    api.down = false;
    const retry = await step.handle('Theft');
    expect(retry.messages[0]).toBe('Added: Theft. Anything else?');
  });

  it('warns once about what the policy may not cover, and still moves on (BR-COV-06)', async () => {
    api.cover = { productCode: 'basic', notCovered: ['theft', 'windscreen'] };
    await step.start();
    await step.handle('Theft');
    await step.handle('Windscreen');

    const reply = await step.handle("That's all");

    expect(reply.messages[1]).toBe(
      'Your Basic policy may not cover: Theft, Windscreen. You can still include it: someone from our team will check your cover.',
    );
    expect(reply.next).toBe('documents');
  });

  it('says nothing about cover when the check fails', async () => {
    api.cover = null;
    await step.start();
    await step.handle('Theft');

    const reply = await step.handle("That's all");

    expect(reply.messages).toEqual(['Thanks. Your report covers: Theft.']);
    expect(reply.next).toBe('documents');
  });

  describe('AI suggestions (BR-INC-08)', () => {
    it('names the suggestions and lists them first, without adding anything', async () => {
      api.advice = { available: true, suggestions: [{ code: 'windscreen', name: 'Windscreen', confidence: 0.9 }] };

      const reply = await step.start();

      expect(reply.messages[0]).toBe('From what you told me, it may be: Windscreen. Tap each one that applies.');
      expect(reply.quickReplies).toEqual(['Windscreen', 'Theft', 'Other / uncertain']);
      expect(api.saved).toEqual([]);
    });

    it('keeps the suggestions first after a tap', async () => {
      api.advice = { available: true, suggestions: [{ code: 'windscreen', name: 'Windscreen', confidence: 0.9 }] };
      await step.start();

      const reply = await step.handle('Theft');

      expect(reply.quickReplies?.slice(0, 2)).toEqual(['Windscreen', 'Other / uncertain']);
    });

    it('shows the normal list when the AI is unavailable or the call fails', async () => {
      api.advice = { available: false, suggestions: [] };
      expect((await step.start()).quickReplies).toEqual(['Theft', 'Windscreen', 'Other / uncertain']);

      api.advice = null;
      const reply = await new ComponentsStep(api as unknown as IncidentApi, current).start();
      expect(reply.messages[0]).toBe('What was damaged? Choose everything that applies, one at a time.');
    });

    it('ignores codes that are not offered and never suggests Other / uncertain', async () => {
      api.advice = {
        available: true,
        suggestions: [
          { code: 'flood', name: 'Flood', confidence: 0.9 },
          { code: 'other_uncertain', name: 'Other / uncertain', confidence: 0.8 },
        ],
      };

      const reply = await step.start();

      expect(reply.messages[0]).toBe('What was damaged? Choose everything that applies, one at a time.');
    });

    it('does not ask the AI again for a resumed report with choices', async () => {
      current.components = ['theft'];
      api.advice = { available: true, suggestions: [{ code: 'windscreen', name: 'Windscreen', confidence: 0.9 }] };

      const reply = await step.start();

      expect(reply.messages).toEqual(['What was damaged? Choose everything that applies, one at a time.', 'So far: Theft.']);
    });
  });
});
