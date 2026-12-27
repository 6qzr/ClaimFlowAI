import { Injectable, inject, signal } from '@angular/core';
import { ChatMessage } from './chat-message';
import { CHAT_STEPS, ChatReply, ChatStep, FIRST_STEP } from './chat-step';

// Runs the conversation: keeps the messages, sends the customer's text to the active
// step, and hands over to the next step when a reply names one.
// Provided by the chat page, so each visit to the page starts a fresh conversation.
@Injectable()
export class ChatService {
  private readonly steps = inject(CHAT_STEPS, { optional: true }) ?? [];
  private current?: ChatStep;
  // The active step's id as a signal, so the page re-checks canRetry() when it changes.
  private readonly stepId = signal<string | undefined>(undefined);
  private nextId = 1;

  readonly messages = signal<ChatMessage[]>([]);
  readonly quickReplies = signal<string[]>([]);
  // False when the step said its quick replies are equal (ChatReply.equalReplies).
  readonly firstReplyIsMain = signal(true);
  // True when the step is waiting for a file (ChatReply.attach).
  readonly attach = signal(false);
  // True while a step is working (the page shows the typing dots and blocks sending).
  readonly busy = signal(false);

  async start(): Promise<void> {
    await this.runStep(FIRST_STEP);
  }

  async send(text: string): Promise<void> {
    const trimmed = text.trim();
    if (!trimmed || this.busy()) {
      return;
    }
    const message = this.add('customer', trimmed);
    await this.handle(message);
  }

  async sendFile(file: File): Promise<void> {
    if (!this.attach() || this.busy()) {
      return;
    }
    await this.handle(this.add('customer', file.name, file));
  }

  // Only the customer's latest message can be sent again, and only while the conversation is
  // still on the step it was sent to. Once the customer has moved on, an old message would be
  // answered in the wrong context, for example a location landing in the sign-in step.
  canRetry(message: ChatMessage): boolean {
    const latest = this.messages()
      .filter((m) => m.author === 'customer')
      .at(-1);
    return message.status === 'failed' && message.id === latest?.id && message.stepId === this.stepId();
  }

  // Sends a failed message again, keeping its place in the conversation.
  async retry(id: number): Promise<void> {
    const message = this.messages().find((m) => m.id === id);
    if (!message || !this.canRetry(message) || this.busy()) {
      return;
    }
    this.setStatus(id, 'sent');
    await this.handle(message);
  }

  private async handle(message: ChatMessage): Promise<void> {
    if (!this.current) {
      return;
    }
    // Kept so they can come back if the step fails: the customer may want to choose again.
    const offered = this.quickReplies();
    const firstIsMain = this.firstReplyIsMain();
    const attach = this.attach();
    this.quickReplies.set([]);
    this.attach.set(false);
    this.busy.set(true);
    try {
      const reply =
        message.file && this.current.handleFile
          ? await this.current.handleFile(message.file)
          : await this.current.handle(message.text);
      await this.apply(reply);
    } catch {
      this.setStatus(message.id, 'failed');
      this.quickReplies.set(offered);
      this.firstReplyIsMain.set(firstIsMain);
      this.attach.set(attach);
    } finally {
      this.busy.set(false);
    }
  }

  private async runStep(id: string): Promise<void> {
    const step = this.steps.find((s) => s.id === id);
    if (!step) {
      // A wrong id in ChatReply.next is a programming mistake, so fail loudly.
      throw new Error(`No chat step is registered with the id '${id}'.`);
    }
    // Switch only once the step has started: if start() fails (the API is down), the
    // conversation stays where it was, so the customer's message can be sent again.
    const reply = await step.start();
    this.current = step;
    this.stepId.set(step.id);
    await this.apply(reply);
  }

  private async apply(reply: ChatReply): Promise<void> {
    for (const text of reply.messages) {
      this.add('bot', text);
    }
    this.quickReplies.set(reply.quickReplies ?? []);
    this.firstReplyIsMain.set(!reply.equalReplies);
    this.attach.set(reply.attach ?? false);
    if (reply.next) {
      await this.runStep(reply.next);
    }
  }

  private add(author: ChatMessage['author'], text: string, file?: File): ChatMessage {
    const message: ChatMessage = { id: this.nextId++, author, text, status: 'sent', file };
    if (author === 'customer') {
      message.stepId = this.current?.id;
    }
    this.messages.update((list) => [...list, message]);
    return message;
  }

  private setStatus(id: number, status: ChatMessage['status']): void {
    this.messages.update((list) => list.map((m) => (m.id === id ? { ...m, status } : m)));
  }
}
