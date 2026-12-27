import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';

import { ClaimDetails } from './claim-details';
import {
  PersonnelApi,
  PersonnelClaimDetails,
  PersonnelTransitionRequest
} from '../personnel-api';

describe('ClaimDetails', () => {

  let claim: PersonnelClaimDetails;

  let lastRequest: PersonnelTransitionRequest | undefined;

  let lastComponentId: string | undefined;

  beforeEach(async () => {

    // Prepare sample claim details
    claim = {
      claimId: '123',
      claimReference: 'AMN-2026-000123',
      status: 'Received',
      isEscalated: false,
      incidentDate: '2026-12-14',
      location: 'Muscat',
      description: 'Car accident',

      components: [
        {
          componentId: '456',
          name: 'Own vehicle damage',
          status: 'PendingRouting'
        }
      ],

      documents: [
        {
          name: 'Police report',
          fileName: 'police-report.pdf',
          status: 'AcceptedForIntake',
          reason: 'Clear document'
        }
      ]
    };

    lastRequest = undefined;
    lastComponentId = undefined;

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

            // Return sample claim data
            getClaimDetails: (reference: string) => {

              if (reference === 'UNKNOWN') {
                return throwError(
                  () => new Error('Not found')
                );
              }

              return of(claim);
            },

            // Simulate a workflow action
            applyTransition: (
              reference: string,
              scenario: string,
              request: PersonnelTransitionRequest,
              componentId?: string
            ) => {

              lastRequest = request;
              lastComponentId = componentId;

              switch (request.action) {

                case 'StartReview':
                  claim.status = 'SupervisorReview';
                  break;

                case 'Forward':
                  claim.status = 'DepartmentalProcessing';
                  claim.components[0].status = 'InDepartment';
                  break;

                case 'Return':
                  claim.status = 'AwaitingInformation';
                  break;

                case 'Escalate':
                  claim.isEscalated = true;
                  break;
              }

              return of({
                claimId: claim.claimId,
                claimReference: claim.claimReference,
                action: request.action,
                claimStatus: claim.status,
                componentId: componentId ?? null,
                componentStatus: componentId
                  ? claim.components[0].status
                  : null,
                departmentCode: request.action === 'Forward'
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

  // Open the claim details page
  async function openClaim(scenario = 'supervisor') {

    const harness = await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(
      `/personnel/claims/AMN-2026-000123?scenario=${scenario}`,
      ClaimDetails
    );

    return { harness, component };
  }

  // Test 1: Check that the component is created
  it('should create', async () => {

    const { component } = await openClaim();

    expect(component).toBeTruthy();
  });

  // Test 2: Display claim information and documents
  it('should display claim details and documents', async () => {

    const { harness } = await openClaim();

    const page = harness.routeNativeElement;

    expect(page?.textContent).toContain('AMN-2026-000123');
    expect(page?.textContent).toContain('Muscat');
    expect(page?.textContent).toContain('Own vehicle damage');
    expect(page?.textContent).toContain('Police report');
    expect(page?.textContent).toContain('AcceptedForIntake');
  });

  // Test 3: Display an error for an unknown claim
  it('should display an error when claim is not found', async () => {

    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl(
      '/personnel/claims/UNKNOWN?scenario=supervisor',
      ClaimDetails
    );

    expect(harness.routeNativeElement?.textContent)
      .toContain('Unable to load claim details.');
  });

  // Test 4: Display Start Review for a received claim
  it('should display start review action', async () => {

    const { harness } = await openClaim();

    expect(harness.routeNativeElement?.textContent)
      .toContain('Start Review');
  });

  // Test 5: Require a reason before performing an action
  it('should disable actions without a reason', async () => {

    const { component } = await openClaim();

    expect(component.actionDisabled()).toBe(true);

    component.reason.set('Documents reviewed');

    expect(component.actionDisabled()).toBe(false);
  });

  // Test 6: Start reviewing the claim
  it('should start reviewing the claim', async () => {

    const { component } = await openClaim();

    component.reason.set('Starting review');

    component.applyAction('StartReview');

    expect(lastRequest?.action).toBe('StartReview');

    expect(component.claim()?.status)
      .toBe('SupervisorReview');
  });

  // Test 7: Forward a component
  it('should forward a component to the department', async () => {

    claim.status = 'SupervisorReview';

    const { component } = await openClaim();

    component.reason.set('Documents reviewed');

    component.applyAction('Forward', '456');

    expect(lastRequest?.action).toBe('Forward');

    expect(lastComponentId).toBe('456');

    expect(component.claim()?.status)
      .toBe('DepartmentalProcessing');

    expect(component.claim()?.components[0].status)
      .toBe('InDepartment');
  });

  // Test 8: Return a claim for additional information
  it('should return a claim for more information', async () => {

    claim.status = 'SupervisorReview';

    const { component } = await openClaim();

    component.reason.set('More information required');

    component.applyAction('Return');

    expect(lastRequest?.action).toBe('Return');

    expect(component.claim()?.status)
      .toBe('AwaitingInformation');
  });

  // Test 9: Escalate the claim
  it('should escalate a claim', async () => {

    const { component } = await openClaim();

    component.reason.set('Senior review required');

    component.applyAction('Escalate');

    expect(lastRequest?.action).toBe('Escalate');

    expect(component.claim()).toBeNull();

    expect(component.success())
      .toContain('Claim escalated');
  });

  // Test 10: Department officers cannot perform supervisor actions
  it('should hide supervisor actions for department officers',
    async () => {

      const { harness, component } =
        await openClaim('department');

      expect(harness.routeNativeElement?.textContent)
        .not.toContain('Supervisor Actions');

      component.reason.set('Test reason');

      component.applyAction('StartReview');

      expect(lastRequest).toBeUndefined();
    });

 // Test 11: Hide escalation for an already escalated claim
it('should hide escalate for an already escalated claim',
  async () => {

    claim.isEscalated = true;

    const { harness } = await openClaim('senior');

    const buttons = Array.from(
      harness.routeNativeElement!.querySelectorAll('button')
    );

    const escalateButton = buttons.find(
      button => button.textContent?.trim() === 'Escalate'
    );

    expect(escalateButton).toBeUndefined();
  });
});