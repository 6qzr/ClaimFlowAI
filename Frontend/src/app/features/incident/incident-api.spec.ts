import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { Draft, IncidentApi } from './incident-api';

describe('IncidentApi', () => {
  const base = `${environment.apiBaseUrl}/api/incidents/drafts`;
  const draft: Draft = { id: 'd1', status: 'Draft', policyId: null, facts: [] };
  let api: IncidentApi;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(IncidentApi);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('creates a draft', async () => {
    const created = api.createDraft();
    backend.expectOne({ method: 'POST', url: base }).flush(draft);

    expect(await created).toEqual(draft);
  });

  it('saves a message and a fact on the draft', async () => {
    const message = api.addMessage('d1', 'A car hit mine');
    const messageCall = backend.expectOne({ method: 'POST', url: `${base}/d1/messages` });
    expect(messageCall.request.body).toEqual({ text: 'A car hit mine' });
    messageCall.flush(draft);
    await message;

    const fact = api.setFact('d1', 'location', 'City Centre Muscat');
    const factCall = backend.expectOne({ method: 'PUT', url: `${base}/d1/facts/location` });
    expect(factCall.request.body).toEqual({ value: 'City Centre Muscat' });
    factCall.flush(draft);
    await fact;
  });

  it('rejects when the API fails, so the chat can offer "Try again"', async () => {
    const created = api.createDraft();
    backend.expectOne(base).flush(null, { status: 503, statusText: 'Unavailable' });

    await expect(created).rejects.toBeTruthy();
  });
});
