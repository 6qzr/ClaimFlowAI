import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { IdentityApi } from './identity-api';

const REPORT = 'Report an incident';
const CONTINUE = 'Continue my report';

// "Ask about my policy": lists the policies the session may see. With Option A that is every
// policy the customer holds; with Option B only the one they signed in with (BR-ID-01, BR-ID-02).
// Answering questions about a policy (RAG) comes later.
export class PoliciesStep implements ChatStep {
  readonly id = 'policies';

  constructor(private readonly api: IdentityApi = inject(IdentityApi)) {}

  async start(): Promise<ChatReply> {
    const policies = await this.api.policies();
    if (policies.length === 0) {
      // BR-ID-07: an authorised driver sees nothing of a company policy with their own details.
      return {
        messages: [
          "I couldn't find a policy you hold. If you drive a company car, sign in with its policy number instead.",
        ],
        quickReplies: [REPORT, CONTINUE],
      };
    }
    return {
      messages: [
        policies.length === 1
          ? 'Here is your policy:'
          : `Here are your ${policies.length} policies:`,
        ...policies.map((p) => `${p.policyNumber}: ${productName(p.productCode)}, ${p.status}`),
        'What would you like to do next?',
      ],
      quickReplies: [REPORT, CONTINUE],
    };
  }

  async handle(text: string): Promise<ChatReply> {
    const answer = text.trim().toLowerCase();
    if (answer === REPORT.toLowerCase()) return { messages: [], next: 'incident' };
    if (answer === CONTINUE.toLowerCase()) return { messages: [], next: 'resume' };
    return {
      messages: ['Please choose one of the options below.'],
      quickReplies: [REPORT, CONTINUE],
    };
  }
}

// "comprehensive" -> "Comprehensive", the product names in BR-COV-01.
function productName(code: string): string {
  return code.charAt(0).toUpperCase() + code.slice(1);
}
