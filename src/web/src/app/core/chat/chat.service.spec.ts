import { TestBed } from '@angular/core/testing';
import { ChatStep, provideChatStep } from './chat-step';
import { ChatService } from './chat.service';

function setup(...steps: ChatStep[]): ChatService {
  TestBed.configureTestingModule({
    providers: [ChatService, ...steps.map((s) => provideChatStep(() => s))],
  });
  return TestBed.inject(ChatService);
}

describe('ChatService', () => {
  it('hands the conversation to the next step', async () => {
    const chat = setup(
      {
        id: 'welcome', owner: 'shell',
        start: async () => ({ messages: ['Hello'] }),
        handle: async () => ({ messages: ['Thanks'], next: 'identify' }),
      },
      {
        id: 'identify', owner: 'T1',
        start: async () => ({ messages: ['Your mobile number?'] }),
        handle: async () => ({ messages: [] }),
      },
    );

    await chat.begin();
    await chat.send('Policy number');

    expect(chat.messages().map((m) => m.text)).toEqual([
      'Hello', 'Policy number', 'Thanks', 'Your mobile number?',
    ]);
  });

  it('keeps a message the API could not take and lets it be resent', async () => {
    let apiUp = false;
    const chat = setup({
      id: 'welcome', owner: 'shell',
      start: async () => ({ messages: [] }),
      handle: async (text) => {
        if (!apiUp) throw new Error('API unreachable');
        return { messages: [`Got: ${text}`] };
      },
    });

    await chat.begin();
    await chat.send('حادث بسيط near Muscat');
    const [failed] = chat.messages();
    expect(failed).toMatchObject({ text: 'حادث بسيط near Muscat', status: 'failed' });

    apiUp = true;
    await chat.resend(failed);
    expect(chat.messages().map((m) => [m.text, m.status])).toEqual([
      ['حادث بسيط near Muscat', 'sent'],
      ['Got: حادث بسيط near Muscat', undefined],
    ]);
  });
});
