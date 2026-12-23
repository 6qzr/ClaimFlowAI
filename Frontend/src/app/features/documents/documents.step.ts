import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { ChatReply, ChatStep } from '../chat/chat-step';
import { CurrentDraft } from '../incident/current-draft';
import { IncidentApi } from '../incident/incident-api';
import { ChecklistItem, ClaimDocument, DocumentApi } from './document-api';

const FINISH = 'Finish for now';
const REPLACE = 'NeedsReplacement';
const MAX_BYTES = 10 * 1024 * 1024;

// Why the API refused a file (BR-DOC-02), in the customer's words.
const REFUSED: Record<string, string> = {
  file_too_large: 'That file is larger than 10 MB. Please attach a smaller one.',
  unsupported_file_type: 'That file is not a PDF, JPEG or PNG. Please attach another one.',
};

// T3's step after the components: one checklist for the whole claim (BR-DOC-01). The customer
// taps a document, attaches the file and sees the result of the check at once.
export class DocumentsStep implements ChatStep {
  readonly id = 'documents';

  private items: ChecklistItem[] = [];
  // The document type the next file is for.
  private selected = '';

  constructor(
    private readonly api: DocumentApi = inject(DocumentApi),
    private readonly incidents: IncidentApi = inject(IncidentApi),
    private readonly current: CurrentDraft = inject(CurrentDraft),
  ) {}

  async start(): Promise<ChatReply> {
    this.items = await this.api.checklist(this.current.id, this.current.components);
    this.selected = '';
    if (this.items.length === 0) {
      // Only "Other / uncertain": a supervisor decides which documents are needed.
      return {
        messages: ["There are no documents to add for now. We'll tell you if we need any."],
      };
    }
    return this.ask('Now the documents for your report. Choose one to add.', this.summary());
  }

  async handle(text: string): Promise<ChatReply> {
    if (this.items.length === 0) {
      return { messages: ["Your report is saved. Sending it isn't connected yet."] };
    }

    const answer = text.trim().toLowerCase();
    const code = this.open().find((c) => name(c).toLowerCase() === answer);
    if (code) {
      await this.incidents.addMessage(this.current.id, text);
      this.selected = code;
      return this.ask(`Attach this document: ${name(code)}. PDF, JPEG or PNG, up to 10 MB.`);
    }

    if (answer === FINISH.toLowerCase()) {
      await this.incidents.addMessage(this.current.id, text);
      this.selected = '';
      return this.ask(
        this.items.every((i) => i.complete)
          ? "Your report and documents are saved. Sending the report isn't connected yet."
          : 'Your report is saved. You can add the other documents later with "Continue my report".',
      );
    }

    return this.ask('Please choose one of the options below.');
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
    return this.items.every((i) => i.complete)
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
    return {
      messages,
      quickReplies: [...this.open().map(name), FINISH],
      equalReplies: true,
      attach: this.selected !== '',
    };
  }

  // The document types the customer can still add: what is missing, and more photos up to the
  // maximum. A Set, because two lines can ask for the same type.
  private open(): string[] {
    const codes = this.items
      .filter((i) => !i.complete || (i.maxFiles > 1 && i.documents.length < i.maxFiles))
      .flatMap((i) => (i.alternative ? [i.documentTypeCode, i.alternative] : [i.documentTypeCode]));
    return [...new Set(codes)];
  }

  private summary(): string {
    return this.items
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

function state(item: ChecklistItem): string {
  if (item.complete) {
    return 'added';
  }
  if (item.documents.some((d) => d.status === REPLACE)) {
    return 'needs replacing';
  }
  return item.minFiles > 1 ? `${item.documents.length} of ${item.minFiles} added` : 'needed';
}
