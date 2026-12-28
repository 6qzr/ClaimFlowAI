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

  it('lists the open drafts and loads one', async () => {
    const summaries = [{ id: 'd1', lastActivityAt: '2026-12-21T06:00:00Z', description: null }];
    const list = api.listDrafts();
    backend.expectOne({ method: 'GET', url: base }).flush(summaries);
    expect(await list).toEqual(summaries);

    const loaded = api.getDraft('d1');
    backend.expectOne({ method: 'GET', url: `${base}/d1` }).flush(draft);
    expect(await loaded).toEqual(draft);
  });

  it('lists the categories and saves the components', async () => {
    const list = api.listCategories();
    backend.expectOne({ method: 'GET', url: `${environment.apiBaseUrl}/api/incidents/categories` }).flush([{ code: 'fire', name: 'Fire' }]);
    expect(await list).toEqual([{ code: 'fire', name: 'Fire' }]);

    const saved = api.setComponents('d1', ['fire']);
    const call = backend.expectOne({ method: 'PUT', url: `${base}/d1/components` });
    expect(call.request.body).toEqual({ categoryCodes: ['fire'] });
    call.flush(draft);
    await saved;
  });

  it('rejects when the API fails, so the chat can offer "Try again"', async () => {
    const created = api.createDraft();
    backend.expectOne(base).flush(null, { status: 503, statusText: 'Unavailable' });

    await expect(created).rejects.toBeTruthy();
  });

  it('asks for possible duplicates of a draft', async () => {
    const found = api.possibleDuplicates('d1');
    backend.expectOne({ method: 'GET', url: `${base}/d1/possible-duplicates` }).flush([]);

    expect(await found).toEqual([]);
  });

  it('asks what the policy may not cover', async () => {
    const found = api.coverage('d1');
    backend.expectOne({ method: 'GET', url: `${base}/d1/coverage` }).flush({ productCode: 'basic', notCovered: ['fire'] });

    expect(await found).toEqual({ productCode: 'basic', notCovered: ['fire'] });
  });

  it('lists the cars and saves the chosen one', async () => {
    const list = api.listVehicles();
    backend.expectOne({ method: 'GET', url: `${environment.apiBaseUrl}/api/identity/vehicles` }).flush([]);
    expect(await list).toEqual([]);

    const saved = api.setVehicle('d1', 'v1');
    const call = backend.expectOne({ method: 'PUT', url: `${base}/d1/vehicle` });
    expect(call.request.body).toEqual({ vehicleId: 'v1' });
    call.flush(draft);
    await saved;
  });
});
