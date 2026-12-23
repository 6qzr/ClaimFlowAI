import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CustomerSession } from '../../core/customer-session';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { AfterSignIn } from './after-sign-in';
import { IdentityApi, StartRequest } from './identity-api';

export const OPTION_A = 'Mobile and licence number';
export const OPTION_B = 'Policy number only';
const NEW_CODE = 'Send a new code';
const OTHER_WAY = 'Sign in another way';

// The API gives this same answer for every failure, so nobody can test who is a customer (BR-ID-03).
const GENERIC = "We couldn't verify those details. Check them and try again.";

type Asking = 'method' | 'mobile' | 'licence' | 'policy' | 'code' | 'done';

// T1's step: checks who the customer is before anything else.
//   Option A (BR-ID-01): mobile + licence number -> sees all of their own policies.
//   Option B (BR-ID-02): policy number only -> sees that one policy. The code goes to the
//   policyholder's mobile, which is the company's for a company car.
// After the 6-digit code is confirmed, the token goes to CustomerSession and the chat moves on
// to where the customer was going (AfterSignIn).
export class SignInStep implements ChatStep {
  readonly id = 'sign-in';

  private asking: Asking = 'method';
  private request: StartRequest = { method: 'A' };
  private challengeId = '';
  // Where the chat goes after sign-in, kept so a retry goes to the same place.
  private nextStep = '';

  constructor(
    private readonly api: IdentityApi = inject(IdentityApi),
    private readonly session: CustomerSession = inject(CustomerSession),
    private readonly afterSignIn: AfterSignIn = inject(AfterSignIn),
  ) {}

  async start(): Promise<ChatReply> {
    // The app keeps one instance of each step, so every sign-in starts from nothing.
    this.asking = 'method';
    this.request = { method: 'A' };
    this.challengeId = '';
    return {
      // Each option explained in one line, so people pick the right one (team design, screen 2).
      messages: [
        'First I need to check who you are. How would you like to sign in?',
        `${OPTION_A}: see all your policies and vehicles.`,
        `${OPTION_B}: for a car that isn't in your name, like a company car. You'll see only that policy.`,
      ],
      quickReplies: [OPTION_A, OPTION_B],
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const answer = text.trim();
    switch (this.asking) {
      case 'method':
        return this.chooseMethod(answer);
      case 'mobile':
        this.request = { method: 'A', mobile: normalizeMobile(answer) };
        this.asking = 'licence';
        return { messages: ['And your driving licence number?'] };
      case 'licence':
        this.request.licenceNumber = answer.toUpperCase();
        return this.sendCode();
      case 'policy':
        this.request = { method: 'B', policyNumber: answer.toUpperCase() };
        return this.sendCode();
      case 'code':
        if (answer.toLowerCase() === NEW_CODE.toLowerCase()) return this.sendCode();
        if (answer.toLowerCase() === OTHER_WAY.toLowerCase()) return this.start();
        // "123 456" -> "123456".
        return this.confirm(answer.replace(/\s/g, ''));
      case 'done':
        // Already signed in: if the next step failed to start, "Try again" lands here.
        // Never send the used code again; just go on to the next step.
        return { messages: [], next: this.nextStep };
    }
  }

  private chooseMethod(answer: string): ChatReply {
    if (answer.toLowerCase() === OPTION_A.toLowerCase()) {
      this.asking = 'mobile';
      return { messages: ['What is your mobile number?'] };
    }
    if (answer.toLowerCase() === OPTION_B.toLowerCase()) {
      this.asking = 'policy';
      return { messages: ['What is your policy number? It looks like AMN-POL-0001.'] };
    }
    return {
      messages: ['Please choose one of the options below.'],
      quickReplies: [OPTION_A, OPTION_B],
    };
  }

  // Asks the API to send a code. The code itself never reaches the web app.
  private async sendCode(): Promise<ChatReply> {
    try {
      const challenge = await this.api.start(this.request);
      this.challengeId = challenge.challengeId;
      this.asking = 'code';
      return {
        messages: [
          `I've sent a 6-digit code to ${challenge.maskedMobile}. It works for 5 minutes.`,
        ],
        quickReplies: [NEW_CODE, OTHER_WAY],
      };
    } catch (error) {
      if (hasStatus(error, 400)) {
        this.asking = 'method';
        return {
          messages: [GENERIC],
          quickReplies: [OPTION_A, OPTION_B],
        };
      }
      if (hasStatus(error, 429)) {
        // BR-ID-03: 3 codes in 15 minutes -> a 15-minute lockout.
        this.asking = 'method';
        return {
          messages: ['Too many attempts. Please try again in 15 minutes.'],
          quickReplies: [OPTION_A, OPTION_B],
        };
      }
      throw error; // API down: the chat marks the message "Not sent" with "Try again".
    }
  }

  private async confirm(code: string): Promise<ChatReply> {
    try {
      const signedIn = await this.api.confirm(this.challengeId, code);
      this.session.signIn(signedIn.token);
      this.nextStep = this.afterSignIn.take();
      this.asking = 'done';
      return { messages: ["Thanks, you're signed in."], next: this.nextStep };
    } catch (error) {
      if (hasStatus(error, 400)) {
        // A wrong, expired or used code all look the same (BR-ID-03). After 3 wrong tries the code is dead.
        return {
          messages: ["That code didn't work. Check it and type it again, or ask for a new code."],
          quickReplies: [NEW_CODE, OTHER_WAY],
        };
      }
      throw error;
    }
  }
}

// "9100 0001" or "+968 9100 0001" -> "+96891000001", the format the API stores.
export function normalizeMobile(text: string): string {
  const digits = text.replace(/[\s-]/g, '');
  if (/^\d{8}$/.test(digits)) return `+968${digits}`;
  if (/^968\d{8}$/.test(digits)) return `+${digits}`;
  return digits;
}

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}
