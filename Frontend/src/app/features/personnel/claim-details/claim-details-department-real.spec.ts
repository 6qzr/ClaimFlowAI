import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';

import { ClaimDetails } from './claim-details';
import {
  PersonnelApi,
  PersonnelClaimDetails
} from '../personnel-api';

describe('Real Department Claim Details', () => {

  let departmentCalls: number;
  let supervisorCalls: number;
  let demoCalls: number;
  let hasSession: boolean;
  let responseStatus: number;

  const claim: PersonnelClaimDetails = {

    claimId: '123',
    claimReference: 'AMN-2026-000001',
    status: 'DepartmentalProcessing',
    incidentDate: '',
    location: '',
    description: '',
    isEscalated: false,

    components: [
      {
        componentId: '456',
        name: 'Own vehicle damage',
        status: 'InDepartment'
      }
    ],

    documents: []
  };

  beforeEach(async () => {

    departmentCalls = 0;
    supervisorCalls = 0;
    demoCalls = 0;
    hasSession = true;
    responseStatus = 200;

    await TestBed.configureTestingModule({

      imports: [ClaimDetails],

      providers: [

        provideRouter([
          {
            path: 'personnel/claims/:reference',
            component: ClaimDetails
          }
        ]),

        {
          provide: PersonnelApi,

          useValue: {

            staffSession: () =>
              hasSession
                ? { role: 'department-officer' }
                : null,

            clearSession: () => {
              hasSession = false;
            },

            getRealDepartmentClaimDetails: () => {

              departmentCalls++;

              if (responseStatus !== 200) {

                return throwError(() => ({
                  status: responseStatus
                }));
              }

              return of(claim);
            },

            getRealClaimDetails: () => {

              supervisorCalls++;

              return of(claim);
            },

            getClaimDetails: () => {

              demoCalls++;

              return of(claim);
            }
          }
        }
      ]

    }).compileComponents();
  });

  async function openClaim() {

    const harness =
      await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(
      '/personnel/claims/AMN-2026-000001?mode=real&scenario=department',
      ClaimDetails
    );

    return { harness, component };
  }

  // Test 1: Use the real department endpoint.
  it('should use the department API', async () => {

    const { component } = await openClaim();

    expect(component.claim()?.components.length)
      .toBe(1);

    expect(departmentCalls).toBe(1);

    expect(supervisorCalls).toBe(0);
    expect(demoCalls).toBe(0);
  });

  // Test 2: Hide restricted information and actions.
  it('should hide restricted information', async () => {

    const { harness } = await openClaim();

    const page = harness.routeNativeElement;

    expect(page?.textContent)
      .toContain('Own vehicle damage');

    expect(page?.textContent)
      .not.toContain('Supervisor Actions');

    expect(page?.textContent)
      .not.toContain('Incident Date:');

    expect(page?.textContent)
      .not.toContain('Description:');

    expect(page?.querySelector('table')?.textContent)
      .not.toContain('File Name');
  });

  // Test 3: Require a valid staff session.
  it('should reject a missing staff session', async () => {

    hasSession = false;

    const { component } = await openClaim();

    expect(component.claim()).toBeNull();

    expect(component.error())
      .toBe('Please sign in from the dashboard.');

    expect(departmentCalls).toBe(0);
  });

  // Test 4: Handle claims outside department scope.
  it('should handle an unavailable claim', async () => {

    responseStatus = 404;

    const { component } = await openClaim();

    expect(component.claim()).toBeNull();

    expect(component.error())
      .toBe('Claim not found or unavailable.');
  });

  // Test 5: Handle expired staff sessions.
  it('should clear an expired session', async () => {

    responseStatus = 401;

    const { component } = await openClaim();

    expect(component.claim()).toBeNull();

    expect(hasSession).toBe(false);

    expect(component.error())
      .toBe('Session expired. Please sign in again.');
  });
});