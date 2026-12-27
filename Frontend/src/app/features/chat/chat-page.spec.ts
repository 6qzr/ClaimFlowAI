import { TestBed } from '@angular/core/testing';
import { ChatPage } from './chat-page';
import { ChatReply, ChatStep, provideChatStep } from './chat-step';

class EchoStep implements ChatStep {
  readonly id = 'welcome';
  async start(): Promise<ChatReply> {
    return { messages: ['What would you like to do?'], quickReplies: ['Report an incident'] };
  }
  async handle(text: string): Promise<ChatReply> {
    return { messages: [`You chose: ${text}`], attach: true };
  }
  async handleFile(file: File): Promise<ChatReply> {
    return { messages: [`You attached: ${file.name}`] };
  }
}

// The steps answer with promises, so let them finish before checking the page.
async function settle(fixture: { detectChanges(): void }): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('ChatPage', () => {
  async function render() {
    TestBed.configureTestingModule({
      imports: [ChatPage],
      providers: [provideChatStep(() => new EchoStep())],
    });
    const fixture = TestBed.createComponent(ChatPage);
    fixture.detectChanges();
    await settle(fixture);
    return { fixture, page: fixture.nativeElement as HTMLElement };
  }

  it('shows the greeting, the safety line and the first step', async () => {
    const { page } = await render();

    expect(page.querySelector('h1')?.textContent).toContain('How can I help you today?');
    expect(page.querySelector('.safety')?.textContent).toContain('call 9999 first');
    expect(page.querySelector('.bubble')?.textContent).toContain('What would you like to do?');
  });

  it('sends a quick reply as the customer message', async () => {
    const { fixture, page } = await render();

    (page.querySelector('.quick-reply') as HTMLButtonElement).click();
    await settle(fixture);

    const bubbles = [...page.querySelectorAll('.bubble')].map((b) => b.textContent?.trim());
    expect(bubbles).toEqual([
      'What would you like to do?',
      'Report an incident',
      'You chose: Report an incident',
    ]);
  });

  it('shows "Attach file" only when the step wants a file, and sends the chosen one', async () => {
    const { fixture, page } = await render();
    expect(page.querySelector('input[type=file]')).toBeNull();
    (page.querySelector('.quick-reply') as HTMLButtonElement).click();
    await settle(fixture);

    const picker = page.querySelector('input[type=file]') as HTMLInputElement;
    Object.defineProperty(picker, 'files', { value: [new File(['x'], 'report.pdf')] });
    picker.dispatchEvent(new Event('change'));
    await settle(fixture);

    const bubbles = [...page.querySelectorAll('.bubble')].map((b) => b.textContent?.trim());
    expect(bubbles.slice(-2)).toEqual(['📎 report.pdf', 'You attached: report.pdf']);
  });

  it('sends typed Arabic text and lets the browser pick its direction', async () => {
    const { fixture, page } = await render();
    const input = page.querySelector('input') as HTMLInputElement;

    input.value = 'صدمتني سيارة';
    input.dispatchEvent(new Event('input'));
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle(fixture);

    const mine = page.querySelector('.from-customer .bubble') as HTMLElement;
    expect(mine.textContent).toBe('صدمتني سيارة');
    expect(mine.getAttribute('dir')).toBe('auto');
    expect(input.value).toBe('');
  });
});
