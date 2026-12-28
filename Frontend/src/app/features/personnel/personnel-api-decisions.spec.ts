import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import {
  provideHttpClientTesting,
  HttpTestingController
} from '@angular/common/http/testing';

import { PersonnelApi } from './personnel-api';
import { environment } from '../../../environments/environment';

describe('Personnel Decision API', () => {

  let api: PersonnelApi;
  let http: HttpTestingController;

  const baseUrl =
    `${environment.apiBaseUrl}/api/personnel`;

  beforeEach(() => {

    TestBed.configureTestingModule({

      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    api = TestBed.inject(PersonnelApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {

    http.verify();
  });

  function signIn(role: string): void {

    api.login('test-staff', 'test-password')
      .subscribe();

    const request = http.expectOne(
      `${baseUrl}/login`
    );

    request.flush({

      token: 'test-token',
      staffId: '123',
      displayName: 'Test Staff',
      role: role,
      departmentCode: 'vehicle_assessment',
      expiresAt: '2099-01-01T00:00:00Z'
    });
  }

  // Test 1: Send approval to the correct endpoint.
  it('should send an authenticated approval request', () => {

    signIn('department-officer');

    api.applyDepartmentDecision('456', {

      action: 'Approve',
      reason: 'Assessment approved'

    }).subscribe();

    const request = http.expectOne(
      `${baseUrl}/components/456/transitions`
    );

    expect(request.request.method)
      .toBe('POST');

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-token');

    expect(request.request.body).toEqual({

      action: 'Approve',
      reason: 'Assessment approved'
    });

    request.flush({
      action: 'Approve',
      componentStatus: 'Approved',
      claimStatus: 'Resolved'
    });
  });

  // Test 2: Send all supported department actions.
  it('should send rejection and other department actions', () => {

    signIn('department-officer');

    const actions = [
      'Reject',
      'RequestInformation',
      'InformationReceived',
      'CloseComponent'
    ] as const;

    for (const action of actions) {

      api.applyDepartmentDecision('456', {

        action,
        reason: 'Workflow test'

      }).subscribe();

      const request = http.expectOne(
        `${baseUrl}/components/456/transitions`
      );

      expect(request.request.method)
        .toBe('POST');

      expect(request.request.headers.get('Authorization'))
        .toBe('Bearer test-token');

      expect(request.request.body.action)
        .toBe(action);

      request.flush({ action });
    }
  });

  // Test 3: Close a master claim.
  it('should send an authenticated claim closure request', () => {

    signIn('supervisor');

    api.applyRealTransition(
      'AMN-2026-000001',
      {
        action: 'CloseClaim',
        reason: 'All components closed'
      }
    ).subscribe();

    const request = http.expectOne(
      `${baseUrl}/claims/AMN-2026-000001/transitions`
    );

    expect(request.request.method)
      .toBe('POST');

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-token');

    expect(request.request.body).toEqual({

      action: 'CloseClaim',
      reason: 'All components closed'
    });

    request.flush({
      action: 'CloseClaim',
      claimStatus: 'Closed'
    });
  });
});