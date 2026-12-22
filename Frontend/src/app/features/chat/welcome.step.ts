import { inject } from '@angular/core';
import { CustomerSession } from '../../core/customer-session';
import { ChatReply, ChatStep } from './chat-step';

// The first step: says what the assistant can do (people shouldn't have to guess)
// and offers the three ways to start.
export class WelcomeStep implements ChatStep {
  readonly id = 'welcome';

  private readonly choices = ['Report an incident', 'Continue my report', 'Ask about my policy'];
  private readonly session = inject(CustomerSession);

  async start(): Promise<ChatReply> {
    return {
      messages: [
        'I can help you report damage to your car, continue a report you started, or answer ' +
          'questions about your policy. You can stop at any time and come back later.',
        'What would you like to do?',
      ],
      quickReplies: this.choices,
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const choice = this.choices.find((c) => c.toLowerCase() === text.trim().toLowerCase());
    if (!choice) {
      return {
        messages: ['Please choose one of the options below, so I know where to start.'],
        quickReplies: this.choices,
      };
    }
    // A signed-in customer goes straight to the incident step, or to their open reports.
    if (this.session.isSignedIn() && choice === 'Report an incident') {
      return { messages: [], next: 'incident' };
    }
    if (this.session.isSignedIn() && choice === 'Continue my report') {
      return { messages: [], next: 'resume' };
    }
    // Everyone else starts with sign-in. When T1's sign-in step is registered,
    // this becomes: return { messages: [], next: 'sign-in' };
    return {
      messages: ["Thanks. First I need to check who you are, but sign-in isn't connected yet."],
      quickReplies: this.choices,
    };
  }
}
