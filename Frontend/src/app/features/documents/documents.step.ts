import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { CurrentDraft } from '../incident/current-draft';
import { IncidentApi } from '../incident/incident-api';
import { ChecklistItem, ClaimDocument, DocumentApi, Receipt } from './document-api';

const SEND = 'Send my claim';
const CONFIRM = 'Yes, send it';
const BACK = 'Go back';
const FINISH = 'Finish for now';
const REPLACE = 'NeedsReplacement';
const MAX_BYTES = 10 * 1024 * 1024;

// Why the API refused a file (BR-DOC-02), in the customer's words.
const REFUSED: Record<string, string> = {
  file_too_large: 'That file is larger than 10 MB. Please attach a smaller one.',
  unsupported_file_type: 'That file is not a PDF, JPEG or PNG. Please attach another one.',
};

// T3's step after the components: one checklist for the whole claim (BR-DOC-01). The customer
// taps a document, attaches the file and sees the result of the check at once, then sends the
// claim and gets the receipt (BR-WF-01).
export class DocumentsStep implements ChatStep {
  readonly id = 'documents';

  private items: ChecklistItem[] = [];
  // The document type the next file is for.
  private selected = '';
  // What the next message answers: the document list, why documents are missing, or "send it?".
  private stage: 'documents' | 'reason' | 'confirm' = 'documents';
  // Why documents are missing (BR-DOC-04); empty when none are.
  private reason = '';
  private receipt?: Receipt;

  constructor(
    private readonly api: DocumentApi = inject(DocumentApi),
    private readonly incidents: IncidentApi = inject(IncidentApi),
    private readonly current: CurrentDraft = inject(CurrentDraft),
  ) {}

  async start(): Promise<ChatReply> {
    this.items = await this.api.checklist(this.current.id, this.current.components);
    this.selected = '';
    this.stage = 'documents';
    this.receipt = undefined;
    if (this.items.length === 0) {
      // Only "Other / uncertain": a supervisor decides which documents are needed.
      return this.ask("There are no documents to add for now. We'll tell you if we need any.");
    }
    return this.ask('Now the documents for your report. Choose one to add.', this.summary());
  }

  async handle(text: string): Promise<ChatReply> {
    if (this.receipt) {
      return {
        messages: [`Your claim is already sent. Your reference is ${this.receipt.reference}.`],
      };
    }

    const answer = text.trim().toLowerCase();
    if (this.stage !== 'documents') {
      return this.handleSending(text, answer);
    }

    const code = this.open().find((c) => name(c).toLowerCase() === answer);
    if (code) {
      await this.incidents.addMessage(this.current.id, text);
      this.selected = code;
      return this.ask(`Attach this document: ${name(code)}. PDF, JPEG or PNG, up to 10 MB.`);
    }

    if (answer === SEND.toLowerCase()) {
      await this.incidents.addMessage(this.current.id, text);
      this.selected = '';
      this.reason = '';
      if (this.ready()) {
        return this.confirm();
      }
      this.stage = 'reason';
      return {
        messages: [
          `Still missing:\n${this.summary(this.items.filter((i) => !i.complete))}`,
          "Why can't you add them? Write the reason, and a supervisor will decide.",
        ],
        quickReplies: [BACK],
        equalReplies: true,
      };
    }

    if (answer === FINISH.toLowerCase()) {
      await this.incidents.addMessage(this.current.id, text);
      this.selected = '';
      return this.ask(
        'Your report is saved but not sent. You can finish it later with "Continue my report".',
      );
    }

    return this.ask('Please choose one of the options below.');
  }

  // After "Send my claim": the reason when documents are missing, then one confirmation.
  private async handleSending(text: string, answer: string): Promise<ChatReply> {
    if (answer === BACK.toLowerCase()) {
      this.stage = 'documents';
      return this.ask('Your claim is not sent yet.', this.summary());
    }
    if (this.stage === 'reason') {
      await this.incidents.addMessage(this.current.id, text);
      this.reason = text.trim();
      return this.confirm();
    }
    if (answer !== CONFIRM.toLowerCase()) {
      return this.confirm();
    }

    // Not kept with addMessage: a sent claim is no longer a draft, so "Try again" would fail there.
    this.receipt = await this.api.submit(this.current.id, this.reason);
    return {
      messages: [
        `Your claim is sent. Your reference is ${this.receipt.reference}.`,
        `Status: ${this.receipt.status}\nSent: ${omanTime(this.receipt.submittedAt)}` +
          (this.receipt.exceptionRequested
            ? '\nA supervisor will look at your reason for the missing documents.'
            : ''),
      ],
    };
  }

  private confirm(): ChatReply {
    this.stage = 'confirm';
    return {
      messages: [
        this.reason
          ? `Send your claim with this reason for the missing documents?\n"${this.reason}"`
          : 'Send your claim now?',
      ],
      quickReplies: [CONFIRM, BACK],
    };
  }

  async handleFile(file: File): Promise<ChatReply> {
    if (file.size > MAX_BYTES) {
      return this.ask(REFUSED['file_too_large']);
    }

    let document: ClaimDocument;
    try {
      const old = this.items
        .flatMap((i) => i.documents)
        .find((d) => d.documentTypeCode === this.selected && d.status === REPLACE);
      document = old
        ? await this.api.replace(old.id, file)
        : await this.api.upload(this.current.id, this.selected, file);
    } catch (error) {
      const refused = error instanceof HttpErrorResponse && REFUSED[error.error?.detail];
      if (refused) {
        return this.ask(refused);
      }
      throw error; // The chat offers "Try again".
    }

    this.record(document);
    if (document.status === REPLACE) {
      return this.ask(`${document.reason}.`);
    }

    const received = `${name(this.selected)} received. ${document.reason}.`;
    if (this.items.some((i) => !i.complete && i.documentTypeCode === this.selected)) {
      return this.ask(received, `${this.summary()}\n\nAttach the next one.`);
    }
    this.selected = '';
    return this.ready()
      ? this.ask(received, 'You have added every document we need.')
      : this.ask(received, this.summary());
  }

  // Updates the list from the upload's answer. Loading it again could fail after the file is
  // already saved, and "Try again" would then upload the same file twice.
  private record(document: ClaimDocument): void {
    for (const item of this.items) {
      if (![item.documentTypeCode, item.alternative].includes(document.documentTypeCode)) {
        continue;
      }
      item.documents = [...item.documents.filter((d) => d.id !== document.id), document];
      item.complete = item.documents.filter((d) => d.status !== REPLACE).length >= item.minFiles;
    }
  }

  // While a document is selected the customer can attach a file, or still choose another one.
  private ask(...messages: string[]): ChatReply {
    const attach = this.selected !== '';
    const documents = this.open().map(name);
    return {
      messages,
      // Sending is the main choice only when nothing is missing.
      quickReplies: this.ready() ? [SEND, ...documents, FINISH] : [...documents, SEND, FINISH],
      equalReplies: attach || !this.ready(),
      attach,
    };
  }

  private ready(): boolean {
    return this.items.every((i) => i.complete);
  }

  // The document types the customer can still add: what is missing, and more photos up to the
  // maximum. A Set, because two lines can ask for the same type.
  private open(): string[] {
    const codes = this.items
      .filter((i) => !i.complete || (i.maxFiles > 1 && i.documents.length < i.maxFiles))
      .flatMap((i) => (i.alternative ? [i.documentTypeCode, i.alternative] : [i.documentTypeCode]));
    return [...new Set(codes)];
  }

  private summary(items = this.items): string {
    return items
      .map((i) => {
        const label = i.alternative
          ? `${name(i.documentTypeCode)} or ${name(i.alternative).toLowerCase()}`
          : name(i.documentTypeCode);
        return `${label}: ${state(i)}`;
      })
      .join('\n');
  }
}

// "police_report" -> "Police report"
function name(code: string): string {
  const words = code.replaceAll('_', ' ');
  return words[0].toUpperCase() + words.slice(1);
}

function omanTime(iso: string): string {
  return new Date(iso).toLocaleString('en-GB', {
    dateStyle: 'long',
    timeStyle: 'short',
    timeZone: 'Asia/Muscat',
  });
}

function state(item: ChecklistItem): string {
  if (item.complete) {
    return 'added';
  }
  if (item.documents.some((d) => d.status === REPLACE)) {
    return 'needs replacing';
  }
  return item.minFiles > 1 ? `${item.documents.length} of ${item.minFiles} added` : 'needed';
}
