import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';

import { ClaimDetails } from './claim-details';
import {
  PersonnelApi,
  PersonnelClaimDetails,
  PersonnelTransitionRequest
} from '../personnel-api';

describe('ClaimDetails Real Mode', () => {

  let claim: PersonnelClaimDetails;
  let role: string;
  let lastRequest: PersonnelTransitionRequest | undefined;
  let lastComponentId: string | undefined;
  let demoCalls: number;

  beforeEach(async () => {

    role = 'supervisor';
    lastRequest = undefined;
    lastComponentId = undefined;
    demoCalls = 0;

    claim = {
      claimId: '123',
      claimReference: 'AMN-2026-000001',
      status: 'Received',
      isEscalated: false,
      incidentDate: '2026-12-14',
      location: 'Muscat',
      description: 'Car accident',
      components: [
        {
          componentId: '456',
          name: 'Own vehicle damage',
          status: 'Confirmed'
        }
      ],
      documents: []
    };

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

            staffSession: () => ({ role }),

            getRealClaimDetails: () => of(claim),

            applyTransition: () => {
              demoCalls++;
              throw new Error('Demo API should not be called.');
            },

            // Simulate an authenticated real workflow action.
            applyRealTransition: (
              reference: string,
              request: PersonnelTransitionRequest,
              componentId?: string
            ) => {

              lastRequest = request;
              lastComponentId = componentId;

              if (request.action === 'StartReview') {
                claim = {
                  ...claim,
                  status: 'SupervisorReview'
                };
              }

              if (request.action === 'Forward') {
                claim = {
                  ...claim,
                  status: 'DepartmentalProcessing',
                  components: claim.components.map(c =>
                    c.componentId === componentId
                      ? { ...c, status: 'InDepartment' }
                      : c
                  )
                };
              }

              return of({
                claimId: claim.claimId,
                claimReference: reference,
                action: request.action,
                claimStatus: claim.status,
                componentId: componentId ?? null,
                componentStatus: componentId
                  ? claim.components[0].status
                  : null,
                departmentCode: componentId
                  ? 'vehicle_assessment'
                  : null,
                isEscalated: claim.isEscalated
              });
            }
          }
        }
      ]
    }).compileComponents();
  });

  async function openClaim() {

    const harness = await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(
      '/personnel/claims/AMN-2026-000001?mode=real',
      ClaimDetails
    );

    return { harness, component };
  }

  // Test 1: Display real supervisor actions.
  it('should display actions for a real supervisor', async () => {

    const { harness } = await openClaim();

    expect(harness.routeNativeElement?.textContent)
      .toContain('Start Review');
  });

  // Test 2: Send StartReview to the real API.
  it('should start review using the real API', async () => {

    const { component } = await openClaim();

    component.reason.set('Documents reviewed');

    component.applyAction('StartReview');

    expect(lastRequest?.action).toBe('StartReview');

    expect(component.claim()?.status)
      .toBe('SupervisorReview');

    expect(demoCalls).toBe(0);
  });

  // Test 3: Forward a confirmed real component.
  it('should forward a confirmed component', async () => {

    claim.status = 'SupervisorReview';

    const { harness, component } = await openClaim();

    expect(harness.routeNativeElement?.textContent)
      .toContain('Forward');

    component.reason.set('Component reviewed');

    component.applyAction('Forward', '456');

    expect(lastRequest?.action).toBe('Forward');
    expect(lastComponentId).toBe('456');

    expect(component.claim()?.status)
      .toBe('DepartmentalProcessing');

    expect(component.claim()?.components[0].status)
      .toBe('InDepartment');

    expect(demoCalls).toBe(0);
  });

  // Test 4: Hide supervisor actions from administrators.
  it('should prevent administrator workflow actions', async () => {

    role = 'administrator';

    const { harness, component } = await openClaim();

    expect(harness.routeNativeElement?.textContent)
      .not.toContain('Supervisor Actions');

    component.reason.set('Test reason');
    component.applyAction('StartReview');

    expect(lastRequest).toBeUndefined();
    expect(demoCalls).toBe(0);
  });
});