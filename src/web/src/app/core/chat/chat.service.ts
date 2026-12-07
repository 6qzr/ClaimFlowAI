import { Injectable, inject, signal } from '@angular/core';
import { CHAT_STEPS, ChatReply, ChatStep, FIRST_STEP } from './chat-step';

export interface ChatMessage {
  from: 'bot' | 'customer';
  text: string;
  /** Customer messages only: 'failed' when the step could not reach the API. */
  status?: 'sent' | 'failed';
}

/** Runs the conversation: keeps the messages and hands control from step to step. */
@Injectable()
export class ChatService {
  private readonly steps = new Map(inject(CHAT_STEPS).map((s): [string, ChatStep] => [s.id, s]));
  private current?: ChatStep;

  readonly messages = signal<ChatMessage[]>([]);
  readonly quickReplies = signal<string[]>([]);
  readonly busy = signal(false);

  async begin(): Promise<void> {
    await this.switchTo(FIRST_STEP);
  }

  /** Sends one customer message. On failure the text is kept and marked for resending. */
  async send(text: string): Promise<void> {
    const trimmed = text.trim();
    if (!trimmed || !this.current || this.busy()) return;

    const message: ChatMessage = { from: 'customer', text: trimmed, status: 'sent' };
    this.messages.update((all) => [...all, message]);
    await this.deliver(message);
  }

  /** Sends a failed message again, in place. */
  async resend(message: ChatMessage): Promise<void> {
    if (message.status !== 'failed' || this.busy()) return;
    this.setStatus(message, 'sent');
    await this.deliver(message);
  }

  private async deliver(message: ChatMessage): Promise<void> {
    this.busy.set(true);
    this.quickReplies.set([]);
    try {
      await this.show(await this.current!.handle(message.text));
    } catch {
      this.setStatus(message, 'failed');
    } finally {
      this.busy.set(false);
    }
  }

  private async switchTo(stepId: string): Promise<void> {
    const step = this.steps.get(stepId);
    if (!step) throw new Error(`No chat step registered with id '${stepId}'.`);
    this.current = step;
    await this.show(await step.start());
  }

  private async show(reply: ChatReply): Promise<void> {
    this.messages.update((all) => [...all, ...reply.messages.map((text) => ({ from: 'bot' as const, text }))]);
    this.quickReplies.set(reply.quickReplies ?? []);
    if (reply.next) await this.switchTo(reply.next);
  }

  private setStatus(message: ChatMessage, status: 'sent' | 'failed'): void {
    this.messages.update((all) => all.map((m) => (m === message ? Object.assign(m, { status }) : m)));
  }
}
