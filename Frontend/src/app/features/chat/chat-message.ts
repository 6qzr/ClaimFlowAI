// One bubble in the conversation.
export interface ChatMessage {
  id: number;
  author: 'bot' | 'customer';
  text: string;
  // 'failed': the step couldn't handle it (for example the API is down); the text is kept for "Try again".
  status: 'sent' | 'failed';
  // The step that was active when the customer sent it (customer messages only), so a retry
  // can tell whether the conversation has moved on since.
  stepId?: string;
  // The attached file, kept for "Try again". The text is then the file's name.
  file?: File;
}
