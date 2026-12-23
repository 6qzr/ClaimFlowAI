import { TestBed } from '@angular/core/testing';
import { ChatService } from './chat.service';
import { CHAT_STEPS, ChatReply, ChatStep, provideChatStep } from './chat-step';

// A step whose answers each test decides.
class FakeStep implements ChatStep {
  constructor(
    public id: string,
    private onStart: ChatReply,
    private onHandle: (text: string) => Promise<ChatReply> = async () => ({ messages: [] }),
  ) {}
  start = async () => this.onStart;
  handle = (text: string) => this.onHandle(text);
}

function setUp(...steps: ChatStep[]): ChatService {
  TestBed.configureTestingModule({
    providers: [ChatService, ...steps.map((s) => provideChatStep(() => s))],
  });
  return TestBed.inject(ChatService);
}

describe('ChatService', () => {
  it('starts with the welcome step and shows its messages and quick replies', async () => {
    const chat = setUp(new FakeStep('welcome', { messages: ['Hello'], quickReplies: ['Report'] }));

    await chat.start();

    expect(chat.messages().map((m) => m.text)).toEqual(['Hello']);
    expect(chat.quickReplies()).toEqual(['Report']);
  });

  it('shows the first quick reply as the main choice unless the step says the options are equal', async () => {
    const chat = setUp(
      new FakeStep('welcome', { messages: [], quickReplies: ['Yes', 'No'] }, async () => ({
        messages: [],
        quickReplies: ['Fire', 'Theft'],
        equalReplies: true,
      })),
    );
    await chat.start();
    expect(chat.firstReplyIsMain()).toBe(true);

    await chat.send('No');

    expect(chat.firstReplyIsMain()).toBe(false);
  });

  it('sends an attached file to the step, and keeps it for "Try again"', async () => {
    const file = new File(['x'], 'report.pdf');
    const received: File[] = [];
    let down = true;
    const step: ChatStep = {
      id: 'welcome',
      start: async () => ({ messages: [], attach: true }),
      handle: async () => ({ messages: [] }),
      handleFile: async (f) => {
        if (down) throw new Error('API down');
        received.push(f);
        return { messages: ['Received'] };
      },
    };
    const chat = setUp(step);
    await chat.start();

    await chat.sendFile(file);
    expect(chat.messages()[0]).toMatchObject({ text: 'report.pdf', status: 'failed' });
    expect(chat.attach()).toBe(true);

    down = false;
    await chat.retry(chat.messages()[0].id);
    expect(received).toEqual([file]);
    expect(chat.messages().map((m) => m.text)).toEqual(['report.pdf', 'Received']);
    expect(chat.attach()).toBe(false);
  });

  it("shows the customer's message, then the step's reply", async () => {
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async (text) => ({ messages: [`You said ${text}`] })),
    );
    await chat.start();

    await chat.send('  hi  ');

    expect(chat.messages().map((m) => [m.author, m.text])).toEqual([
      ['customer', 'hi'],
      ['bot', 'You said hi'],
    ]);
  });

  it('hands over to the next step and shows its first messages', async () => {
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async () => ({ messages: ['OK'], next: 'sign-in' })),
      new FakeStep('sign-in', { messages: ['How would you like to sign in?'], quickReplies: ['A', 'B'] }),
    );
    await chat.start();

    await chat.send('Report an incident');

    expect(chat.messages().map((m) => m.text)).toEqual([
      'Report an incident',
      'OK',
      'How would you like to sign in?',
    ]);
    expect(chat.quickReplies()).toEqual(['A', 'B']);
  });

  it('keeps a message the step could not handle, and sends it again on retry', async () => {
    let apiUp = false;
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async () => {
        if (!apiUp) throw new Error('API down');
        return { messages: ['Got it'] };
      }),
    );
    await chat.start();

    await chat.send('City Centre Muscat');
    const failed = chat.messages()[0];
    expect(failed.status).toBe('failed');
    expect(chat.busy()).toBe(false);

    apiUp = true;
    await chat.retry(failed.id);

    expect(chat.messages().map((m) => [m.text, m.status])).toEqual([
      ['City Centre Muscat', 'sent'],
      ['Got it', 'sent'],
    ]);
  });

  it('does not retry an old message once the conversation has moved to another step', async () => {
    let calls = 0;
    const signIn = new FakeStep('sign-in', { messages: ['How would you like to sign in?'] });
    const signInHandle = vi.spyOn(signIn, 'handle');
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async () => {
        calls++;
        if (calls === 1) throw new Error('API down');
        return { messages: [], next: 'sign-in' };
      }),
      signIn,
    );
    await chat.start();
    await chat.send('City Centre Muscat');
    const failed = chat.messages()[0];

    await chat.send('Report an incident');
    await chat.retry(failed.id);

    expect(chat.canRetry(failed)).toBe(false);
    expect(signInHandle).not.toHaveBeenCalled();
    expect(chat.messages()[0].status).toBe('failed');
  });

  it('only offers a retry for the latest message, even on the same step', async () => {
    let calls = 0;
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async () => {
        calls++;
        if (calls === 1) throw new Error('API down');
        return { messages: ['Got it'] };
      }),
    );
    await chat.start();
    await chat.send('first');
    const failed = chat.messages()[0];
    expect(chat.canRetry(failed)).toBe(true);

    await chat.send('second');

    expect(chat.canRetry(failed)).toBe(false);
  });

  it('puts the quick replies back when a message fails', async () => {
    const chat = setUp(
      new FakeStep('welcome', { messages: [], quickReplies: ['Report', 'Continue'] }, async () => {
        throw new Error('API down');
      }),
    );
    await chat.start();

    await chat.send('Report');

    expect(chat.quickReplies()).toEqual(['Report', 'Continue']);
  });

  it('stays on the step when the next one fails to start, so the message can be retried', async () => {
    let apiUp = false;
    const chat = setUp(
      new FakeStep('welcome', { messages: [] }, async () => ({ messages: [], next: 'incident' })),
      new FakeStep('incident', { messages: ['What happened?'] }),
    );
    const incident = TestBed.inject(CHAT_STEPS).find((s) => s.id === 'incident')!;
    vi.spyOn(incident, 'start').mockImplementation(async () => {
      if (!apiUp) throw new Error('API down');
      return { messages: ['What happened?'] };
    });
    await chat.start();

    await chat.send('Report an incident');
    const failed = chat.messages()[0];
    expect(chat.canRetry(failed)).toBe(true);

    apiUp = true;
    await chat.retry(failed.id);

    expect(chat.messages().map((m) => m.text)).toEqual(['Report an incident', 'What happened?']);
  });

  it('ignores an empty message', async () => {
    const chat = setUp(new FakeStep('welcome', { messages: [] }));
    await chat.start();

    await chat.send('   ');

    expect(chat.messages()).toEqual([]);
  });

  it('fails loudly when a reply names a step that is not registered', async () => {
    const chat = setUp(new FakeStep('welcome', { messages: [], next: 'missing' }));

    await expect(chat.start()).rejects.toThrow("No chat step is registered with the id 'missing'.");
  });
});
