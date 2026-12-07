import { InjectionToken, Provider } from '@angular/core';

/**
 * The chat step hand-off (design D8). The shell owns the chat frame; T1, T2 and T3 each
 * register their own steps with provideChatStep(), so no module edits another's code.
 */
export type StepOwner = 'shell' | 'T1' | 'T2' | 'T3';

/** What a step answers: bot messages, optional quick replies, and optionally the next step. */
export interface ChatReply {
  messages: string[];
  quickReplies?: string[];
  /** Id of the step that takes over after this reply. */
  next?: string;
}

export interface ChatStep {
  id: string;
  owner: StepOwner;
  /** Called when the step takes over the conversation. */
  start(): Promise<ChatReply>;
  /** Called with each customer message while the step is active. Rejects if the API fails. */
  handle(input: string): Promise<ChatReply>;
}

export const CHAT_STEPS = new InjectionToken<ChatStep[]>('CHAT_STEPS');

/** The id of the step the conversation starts with. */
export const FIRST_STEP = 'welcome';

export function provideChatStep(step: () => ChatStep): Provider {
  return { provide: CHAT_STEPS, useFactory: step, multi: true };
}
