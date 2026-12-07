import { ChatReply, ChatStep } from './chat-step';

const IDENTIFY_BY = ['Mobile number and licence', 'Policy number'];

/**
 * The shell's demo step. It greets the customer and offers the two ways to identify.
 * T1 replaces the placeholder answer by registering the identification step and
 * returning `next: '<its step id>'` from here.
 */
export function welcomeStep(): ChatStep {
  return {
    id: 'welcome',
    owner: 'shell',
    async start(): Promise<ChatReply> {
      return {
        messages: [
          'Welcome to Aman Insurance claims.',
          'To start, how would you like to identify yourself?',
        ],
        quickReplies: IDENTIFY_BY,
      };
    },
    async handle(input: string): Promise<ChatReply> {
      return {
        messages: [
          `You chose: ${input}.`,
          'Identification is not connected yet: it arrives with the T1 module.',
        ],
        quickReplies: IDENTIFY_BY,
      };
    },
  };
}
