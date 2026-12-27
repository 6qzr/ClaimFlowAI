import { HttpErrorResponse } from '@angular/common/http';
import { CurrentDraft } from '../incident/current-draft';
import { IncidentApi } from '../incident/incident-api';
import { ChecklistItem, ClaimDocument, DocumentApi } from './document-api';
import { DocumentsStep } from './documents.step';

function line(
  documentTypeCode: string,
  minFiles = 1,
  maxFiles = 1,
  alternative: string | null = null,
): ChecklistItem {
  return { documentTypeCode, alternative, minFiles, maxFiles, complete: false, documents: [] };
}

// Answers like the API's mock check: "blurry" in the file name needs replacing.
class FakeApi {
  items: ChecklistItem[] = [line('police_report'), line('vehicle_registration')];
  calls: string[] = [];
  error?: unknown;
  private types = new Map<string, string>();

  async checklist(_id: string, categories: string[]): Promise<ChecklistItem[]> {
    this.calls.push(`checklist ${categories}`);
    return this.items;
  }
  async upload(_id: string, type: string, file: File): Promise<ClaimDocument> {
    const id = `doc${this.types.size + 1}`;
    this.calls.push(`upload ${type}`);
    return this.answer(id, type, file);
  }
  async replace(id: string, file: File): Promise<ClaimDocument> {
    this.calls.push(`replace ${id}`);
    return this.answer(id, this.types.get(id)!, file);
  }
  private answer(id: string, documentTypeCode: string, file: File): ClaimDocument {
    if (this.error) throw this.error;
    this.types.set(id, documentTypeCode);
    return file.name.includes('blurry')
      ? {
          id,
          documentTypeCode,
          status: 'NeedsReplacement',
          reason: 'The image is blurry; upload a clearer one',
        }
      : {
          id,
          documentTypeCode,
          status: 'AcceptedForIntake',
          reason: 'Readable and the right kind of document',
        };
  }
}

const good = new File(['x'], 'good.pdf');
const blurry = new File(['x'], 'blurry.pdf');

describe('DocumentsStep', () => {
  let api: FakeApi;
  let step: DocumentsStep;
  let words: string[];

  beforeEach(() => {
    api = new FakeApi();
    words = [];
    const current = new CurrentDraft();
    current.set('c1', ['theft']);
    const incidents = { addMessage: async (_id: string, text: string) => words.push(text) };
    step = new DocumentsStep(
      api as unknown as DocumentApi,
      incidents as unknown as IncidentApi,
      current,
    );
  });

  it('lists the documents the components need', async () => {
    const reply = await step.start();

    expect(api.calls).toEqual(['checklist theft']);
    expect(reply.messages[1]).toBe('Police report: needed\nVehicle registration: needed');
    expect(reply.quickReplies).toEqual(['Police report', 'Vehicle registration', 'Finish for now']);
    expect(reply.attach).toBe(false);
  });

  it('uploads the chosen document and shows what is left', async () => {
    await step.start();

    expect((await step.handle('police report')).attach).toBe(true);
    const reply = await step.handleFile(good);

    expect(words).toEqual(['police report']);
    expect(api.calls.at(-1)).toBe('upload police_report');
    expect(reply.messages).toEqual([
      'Police report received. Readable and the right kind of document.',
      'Police report: added\nVehicle registration: needed',
    ]);
    expect(reply.quickReplies).toEqual(['Vehicle registration', 'Finish for now']);
    expect(reply.attach).toBe(false);
  });

  it('says when every document is added', async () => {
    api.items = [line('police_report')];
    await step.start();
    await step.handle('Police report');

    expect((await step.handleFile(good)).messages[1]).toBe(
      'You have added every document we need.',
    );
    expect((await step.handle('Finish for now')).messages[0]).toContain(
      'Your report and documents are saved.',
    );
  });

  it('replaces a document that needs replacing instead of adding another', async () => {
    await step.start();
    await step.handle('Police report');

    const refused = await step.handleFile(blurry);
    expect(refused.messages).toEqual(['The image is blurry; upload a clearer one.']);
    expect(refused.attach).toBe(true);

    await step.handleFile(good);
    expect(api.calls.slice(1)).toEqual(['upload police_report', 'replace doc1']);
  });

  it('keeps asking for photos until there are enough, then allows more', async () => {
    api.items = [line('damage_photo', 2, 3)];
    await step.start();
    await step.handle('Damage photo');

    const first = await step.handleFile(good);
    expect(first.messages[1]).toContain('Damage photo: 1 of 2 added');
    expect(first.attach).toBe(true);

    const second = await step.handleFile(good);
    expect(second.attach).toBe(false);
    expect(second.quickReplies).toEqual(['Damage photo', 'Finish for now']);

    await step.handle('Damage photo');
    expect((await step.handleFile(good)).quickReplies).toEqual(['Finish for now']);
  });

  it('accepts either document when the line has an alternative', async () => {
    api.items = [line('police_report', 1, 1, 'incident_report')];
    const start = await step.start();
    expect(start.messages[1]).toBe('Police report or incident report: needed');

    // The blurry police report must not become an incident report.
    await step.handle('Police report');
    await step.handleFile(blurry);
    await step.handle('Incident report');
    await step.handleFile(good);

    expect(api.calls.at(-1)).toBe('upload incident_report');
  });

  it('explains a refused file and lets the customer attach another', async () => {
    await step.start();
    await step.handle('Police report');
    api.error = new HttpErrorResponse({ status: 400, error: { detail: 'unsupported_file_type' } });

    const reply = await step.handleFile(good);

    expect(reply.messages).toEqual([
      'That file is not a PDF, JPEG or PNG. Please attach another one.',
    ]);
    expect(reply.attach).toBe(true);
  });

  it('does not send a file over 10 MB', async () => {
    await step.start();
    await step.handle('Police report');

    const reply = await step.handleFile({ name: 'big.pdf', size: 10 * 1024 * 1024 + 1 } as File);

    expect(reply.messages[0]).toContain('larger than 10 MB');
    expect(api.calls).toHaveLength(1);
  });

  it('rejects when the API is down, so the chat can offer "Try again"', async () => {
    await step.start();
    await step.handle('Police report');
    api.error = new HttpErrorResponse({ status: 0 });

    await expect(step.handleFile(good)).rejects.toBe(api.error);
  });

  it('has nothing to add when a supervisor decides the documents', async () => {
    api.items = [];

    const reply = await step.start();

    expect(reply.messages[0]).toContain('no documents to add for now');
    expect((await step.handle('ok')).messages[0]).toContain('Your report is saved.');
  });
});
