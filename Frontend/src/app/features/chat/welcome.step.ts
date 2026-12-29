import { inject } from '@angular/core';
import { CustomerSession } from '../../core/customer-session';
import { AfterSignIn } from '../identity/after-sign-in';
import { ChatReply, ChatStep } from './chat-step';

export class WelcomeStep implements ChatStep {

  readonly id = 'welcome';

  private readonly choices = [
    'Report an incident',
    'Continue my report',
    'Ask about my policy',
    'Track my claims'
  ];

  private readonly session = inject(CustomerSession);
  private readonly afterSignIn = inject(AfterSignIn);

  private readonly nextStep: Record<string, string> = {
    'Report an incident': 'incident',
    'Continue my report': 'resume',
    'Ask about my policy': 'policies',
    'Track my claims': 'customer-claims'
  };

  async start(): Promise<ChatReply> {

    return {
      messages: [
        'I can help you report damage to your car, ' +
        'continue a report you started, answer questions ' +
        'about your policy, or track your submitted claims. ' +
        'You can stop at any time and come back later.',

        'What would you like to do?'
      ],
      quickReplies: this.choices
    };
  }

  async handle(text: string): Promise<ChatReply> {

    const choice = this.choices.find(
      c => c.toLowerCase() === text.trim().toLowerCase()
    );

    if (!choice) {

      return {
        messages: [
          'Please choose one of the options below, so I know where to start.'
        ],
        quickReplies: this.choices
      };
    }

    if (this.session.isSignedIn()) {

      return {
        messages: [],
        next: this.nextStep[choice]
      };
    }

    this.afterSignIn.set(this.nextStep[choice]);

    return {
      messages: [],
      next: 'sign-in'
    };
  }
}