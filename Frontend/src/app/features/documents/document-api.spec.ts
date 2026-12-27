import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { DocumentApi } from './document-api';

describe('DocumentApi', () => {
  const base = `${environment.apiBaseUrl}/api/documents`;
  const file = new File(['%PDF-'], 'report.pdf');
  let api: DocumentApi;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(DocumentApi);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('loads one checklist for all the categories', async () => {
    const list = api.checklist('c1', ['theft', 'windscreen']);
    const call = backend.expectOne((r) => r.url === `${base}/claims/c1/checklist`);
    expect(call.request.params.get('categories')).toBe('theft,windscreen');
    call.flush([]);

    expect(await list).toEqual([]);
  });

  it('uploads a file with its document type', async () => {
    const uploaded = api.upload('c1', 'police_report', file);
    const call = backend.expectOne({ method: 'POST', url: `${base}/claims/c1/documents` });
    expect(call.request.body.get('documentTypeCode')).toBe('police_report');
    expect(call.request.body.get('file').name).toBe('report.pdf');
    call.flush({});
    await uploaded;
  });

  it('replaces a document', async () => {
    const replaced = api.replace('doc1', file);
    const call = backend.expectOne({ method: 'POST', url: `${base}/doc1/files` });
    expect(call.request.body.get('file').name).toBe('report.pdf');
    call.flush({});
    await replaced;
  });

  it('submits the claim, with a reason only when documents are missing', async () => {
    for (const reason of ['', 'Lost']) {
      const submitted = api.submit('c1', reason);
      const call = backend.expectOne({ method: 'POST', url: `${base}/claims/c1/submission` });
      expect(call.request.body).toEqual({
        exceptionRequested: reason !== '',
        exceptionReason: reason || null,
      });
      call.flush({});
      await submitted;
    }
  });
});
