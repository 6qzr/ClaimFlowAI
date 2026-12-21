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
  private nextId = 1;

  readonly messages = signal<ChatMessage[]>([]);
  readonly quickReplies = signal<string[]>([]);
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

  // Sends a failed message again, keeping its place in the conversation.
  async retry(id: number): Promise<void> {
    const message = this.messages().find((m) => m.id === id && m.status === 'failed');
    if (!message || this.busy()) {
      return;
    }
    this.setStatus(id, 'sent');
    await this.handle(message);
  }

  private async handle(message: ChatMessage): Promise<void> {
    if (!this.current) {
      return;
    }
    this.quickReplies.set([]);
    this.busy.set(true);
    try {
      const reply = await this.current.handle(message.text);
      await this.apply(reply);
    } catch {
      this.setStatus(message.id, 'failed');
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
    this.current = step;
    await this.apply(await step.start());
  }

  private async apply(reply: ChatReply): Promise<void> {
    for (const text of reply.messages) {
      this.add('bot', text);
    }
    this.quickReplies.set(reply.quickReplies ?? []);
    if (reply.next) {
      await this.runStep(reply.next);
    }
  }

  private add(author: ChatMessage['author'], text: string): ChatMessage {
    const message: ChatMessage = { id: this.nextId++, author, text, status: 'sent' };
    this.messages.update((list) => [...list, message]);
    return message;
  }

  private setStatus(id: number, status: ChatMessage['status']): void {
    this.messages.update((list) => list.map((m) => (m.id === id ? { ...m, status } : m)));
  }
}
