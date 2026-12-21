import { TestBed } from '@angular/core/testing';
import { ChatService } from './chat.service';
import { ChatReply, ChatStep, provideChatStep } from './chat-step';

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
