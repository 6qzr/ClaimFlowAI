import { InjectionToken, Provider } from '@angular/core';

// The customer chat is one conversation made of steps: welcome, sign-in (T1),
// the incident (T2), documents (T3). The chat page only runs the conversation;
// each area writes its own steps and registers them with provideChatStep(),
// so no area edits another area's code.

// What a step answers with.
export interface ChatReply {
  // Bot messages, shown in order.
  messages: string[];
  // Buttons under the last message. Tapping one sends its text as the customer's message.
  quickReplies?: string[];
  // The first quick reply is shown as the main choice ("Yes", "Looks right"). Set this when the
  // options are equal, such as a list of categories, so none of them looks recommended.
  equalReplies?: boolean;
  // Shows an "Attach file" button. The chosen file goes to the step's handleFile().
  attach?: boolean;
  // Id of the step that takes over after this reply.
  next?: string;
}

export interface ChatStep {
  // Unique id, used in ChatReply.next. Example: 'sign-in'.
  id: string;
  // Called when the step takes over the conversation.
  start(): Promise<ChatReply>;
  // Called with each customer message while this step is active.
  // Throw (or reject) when the API call fails: the chat marks the message "Not sent".
  handle(text: string): Promise<ChatReply>;
  // Called with the file the customer attached. Needed only by steps that set ChatReply.attach.
  handleFile?(file: File): Promise<ChatReply>;
}

export const CHAT_STEPS = new InjectionToken<ChatStep[]>('CHAT_STEPS');

// The step the conversation starts with.
export const FIRST_STEP = 'welcome';

// Registers a step. Example in app.config.ts: provideChatStep(() => new WelcomeStep()).
// The factory runs in an injection context, so a step can use inject() for its services.
export function provideChatStep(step: () => ChatStep): Provider {
  return { provide: CHAT_STEPS, useFactory: step, multi: true };
}
