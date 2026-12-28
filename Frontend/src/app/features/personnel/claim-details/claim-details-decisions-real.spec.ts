import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';

import { ClaimDetails } from './claim-details';

import {
  PersonnelApi,
  PersonnelClaimDetails,
  DepartmentDecisionRequest,
  DepartmentDecisionAction,
  PersonnelTransitionRequest
} from '../personnel-api';

describe('Real Department Decisions', () => {

  let claim: PersonnelClaimDetails;

  let role: string | null;
  let responseStatus: number;

  let departmentRequests: {
    componentId: string;
    request: DepartmentDecisionRequest;
  }[];

  let supervisorRequests: PersonnelTransitionRequest[];

  beforeEach(async () => {

    role = 'department-officer';
    responseStatus = 200;

    departmentRequests = [];
    supervisorRequests = [];

    claim = {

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
              role ? { role } : null,

            clearSession: () => {
              role = null;
            },

            getRealDepartmentClaimDetails: () =>
              of(claim),

            getRealClaimDetails: () =>
              of(claim),

            getClaimDetails: () =>
              of(claim),

            applyDepartmentDecision: (
              componentId: string,
              request: DepartmentDecisionRequest
            ) => {

              departmentRequests.push({
                componentId,
                request
              });

              if (responseStatus !== 200) {

                return throwError(() => ({
                  status: responseStatus,
                  error: {
                    message: 'Decision not allowed.'
                  }
                }));
              }

              let componentStatus = '';

              switch (request.action) {

                case 'Approve':
                  componentStatus = 'Approved';
                  break;

                case 'Reject':
                  componentStatus = 'Rejected';
                  break;

                case 'RequestInformation':
                  componentStatus = 'AwaitingInformation';
                  break;

                case 'InformationReceived':
                  componentStatus = 'InDepartment';
                  claim.status = 'DepartmentalProcessing';
                  break;

                case 'CloseComponent':
                  componentStatus = 'Closed';
                  break;
              }

              const target = claim.components.find(
                component => component.componentId === componentId
              );

              if (!target) {
                throw new Error('Component not found');
              }

              target.status = componentStatus;

              if (
                claim.components.every(component =>
                  ['Approved', 'Rejected', 'Closed']
                    .includes(component.status)
                )
              ) {
                claim.status = 'Resolved';
              }

              return of({

                claimId: claim.claimId,

                componentId,

                claimReference: claim.claimReference,

                claimStatus: claim.status,

                componentStatus,

                departmentCode: 'vehicle_assessment',

                action: request.action
              });
            },

            applyRealTransition: (
              reference: string,
              request: PersonnelTransitionRequest
            ) => {

              supervisorRequests.push(request);

              return of({

                claimId: claim.claimId,

                componentId: null,

                claimReference: reference,

                action: request.action,

                claimStatus: 'Closed',

                componentStatus: null,

                departmentCode: null,

                isEscalated: false
              });
            }
          }
        }
      ]

    }).compileComponents();
  });

  async function openClaim(
    scenario = 'department',
    mode = 'real'
  ) {

    const harness =
      await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(

      `/personnel/claims/AMN-2026-000001?mode=${mode}&scenario=${scenario}`,

      ClaimDetails
    );

    return { harness, component };
  }

  // Test 1: Show department decision buttons.
  it('should show available department decisions', async () => {

    const { harness, component } = await openClaim();

    expect(component.hasDepartmentActions())
      .toBe(true);

    const page = harness.routeNativeElement;

    expect(page?.textContent).toContain('Approve');
    expect(page?.textContent).toContain('Reject');
    expect(page?.textContent).toContain('Request Information');

    expect(page?.textContent)
      .not.toContain('Supervisor Actions');
  });

  // Test 2: Require a valid reason.
  it('should disable actions without a reason', async () => {

    const { component } = await openClaim();

    expect(component.departmentActionDisabled())
      .toBe(true);

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(departmentRequests.length)
      .toBe(0);
  });

  // Test 3: Approve an assigned component.
  it('should approve a component', async () => {

    const { component } = await openClaim();

    component.departmentReason.set(
      'Vehicle assessment approved'
    );

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(departmentRequests.length).toBe(1);

    expect(departmentRequests[0]).toEqual({

      componentId: '456',

      request: {
        action: 'Approve',
        reason: 'Vehicle assessment approved'
      }
    });

    expect(component.claim()?.status)
      .toBe('Resolved');

    expect(component.claim()?.components[0].status)
      .toBe('Approved');
  });

  // Test 4: Reject an assigned component.
  it('should reject a component', async () => {

    const { component } = await openClaim();

    component.departmentReason.set(
      'Assessment rejected'
    );

    component.applyDepartmentAction(
      'Reject',
      '456'
    );

    expect(departmentRequests[0].request.action)
      .toBe('Reject');

    expect(component.claim()?.components[0].status)
      .toBe('Rejected');
  });
  // Test 5: Request information without blocking the claim.
  it('should request additional information', async () => {

    const { component } = await openClaim();

    component.departmentReason.set(
      'Additional vehicle photos required'
    );

    component.applyDepartmentAction(
      'RequestInformation',
      '456'
    );

    expect(component.claim()?.status)
      .toBe('DepartmentalProcessing');

    expect(component.claim()?.components[0].status)
      .toBe('AwaitingInformation');

    expect(
      component.departmentActions(claim.components[0])
    ).toEqual(['InformationReceived']);
  });
  // Test 6: Close an approved component.
  it('should close an approved component', async () => {

    claim.status = 'Resolved';
    claim.components[0].status = 'Approved';

    const { component } = await openClaim();

    component.departmentReason.set(
      'Assessment completed'
    );

    component.applyDepartmentAction(
      'CloseComponent',
      '456'
    );

    expect(departmentRequests[0].request.action)
      .toBe('CloseComponent');

    expect(component.claim()).toBeNull();

    expect(component.success())
      .toContain('Component closed successfully');
  });

  // Test 7: Allow closure after rejection.
  it('should allow closing rejected components', async () => {

    claim.status = 'Resolved';
    claim.components[0].status = 'Rejected';

    const { component } = await openClaim();

    const actions: DepartmentDecisionAction[] =
      component.departmentActions(claim.components[0]);

    expect(actions).toEqual(['CloseComponent']);
  });
  // Test 8: Prevent approval while awaiting information.
  it('should prevent approval while awaiting information', async () => {

    claim.status = 'DepartmentalProcessing';

    claim.components[0].status =
      'AwaitingInformation';

    const { component } = await openClaim();

    component.departmentReason.set('New decision');

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(
      component.departmentActions(claim.components[0])
    ).toEqual(['InformationReceived']);

    expect(departmentRequests.length)
      .toBe(0);
  });
  // Test 9: Prevent unauthorized roles.
  it('should prevent administrators from making decisions', async () => {

    role = 'administrator';

    const { component } = await openClaim();

    component.departmentReason.set('Approval');

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(component.hasDepartmentActions())
      .toBe(false);

    expect(departmentRequests.length)
      .toBe(0);
  });

  // Test 10: Preserve demo mode.
  it('should not enable real decisions in demo mode', async () => {

    const { component } =
      await openClaim('department', 'demo');

    expect(component.isDepartmentOfficer())
      .toBe(false);

    expect(component.hasDepartmentActions())
      .toBe(false);
  });

  // Test 11: Close a completed master claim.
  it('should allow a supervisor to close a completed claim', async () => {

    role = 'supervisor';

    claim.status = 'Resolved';
    claim.components[0].status = 'Closed';

    const { component } =
      await openClaim('supervisor');

    expect(component.canCloseClaim())
      .toBe(true);

    component.reason.set(
      'All components are closed'
    );

    component.applyAction('CloseClaim');

    expect(supervisorRequests.length)
      .toBe(1);

    expect(supervisorRequests[0].action)
      .toBe('CloseClaim');

    expect(component.success())
      .toContain('Claim closed successfully');
  });

  // Test 12: Prevent premature claim closure.
  it('should prevent closing claims with open components', async () => {

    role = 'supervisor';

    claim.status = 'Resolved';
    claim.components[0].status = 'Approved';

    const { component } =
      await openClaim('supervisor');

    component.reason.set('Close claim');

    expect(component.canCloseClaim())
      .toBe(false);

    component.applyAction('CloseClaim');

    expect(supervisorRequests.length)
      .toBe(0);
  });

  // Test 13: Handle expired sessions.
  it('should clear an expired session', async () => {

    responseStatus = 401;

    const { component } = await openClaim();

    component.departmentReason.set('Approval');

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(role).toBeNull();

    expect(component.claim()).toBeNull();

    expect(component.saving()).toBe(false);

    expect(component.actionError())
      .toBe('Session expired. Please sign in again.');
  });

  // Test 14: Handle invalid workflow transitions.
  it('should display workflow conflict errors', async () => {

    responseStatus = 409;

    const { component } = await openClaim();

    component.departmentReason.set('Approval');

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(component.actionError())
      .toBe('Decision not allowed.');

    expect(component.saving()).toBe(false);
  });
  // Test 15: Resume a component after information is received.
  it('should resume processing after information is received', async () => {

    claim.status = 'DepartmentalProcessing';

    claim.components[0].status =
      'AwaitingInformation';

    const { harness, component } = await openClaim();

    expect(harness.routeNativeElement?.textContent)
      .toContain('Information Received');

    component.departmentReason.set(
      'Requested documents received'
    );

    component.applyDepartmentAction(
      'InformationReceived',
      '456'
    );

    expect(departmentRequests[0].request.action)
      .toBe('InformationReceived');

    expect(component.claim()?.components[0].status)
      .toBe('InDepartment');

    expect(
      component.departmentActions(claim.components[0])
    ).toEqual([
      'Approve',
      'Reject',
      'RequestInformation'
    ]);
  });

  // Test 16: Waiting components do not block other components.
  it('should allow decisions on other components', async () => {

    claim.components[0].status =
      'AwaitingInformation';

    claim.components.push({
      componentId: '789',
      name: 'Windscreen damage',
      status: 'InDepartment'
    });

    const { component } = await openClaim();

    component.departmentReason.set(
      'Windscreen assessment approved'
    );

    component.applyDepartmentAction(
      'Approve',
      '789'
    );

    expect(component.claim()?.components[0].status)
      .toBe('AwaitingInformation');

    expect(component.claim()?.components[1].status)
      .toBe('Approved');

    expect(component.claim()?.status)
      .toBe('DepartmentalProcessing');

    component.departmentReason.set(
      'Requested documents received'
    );

    component.applyDepartmentAction(
      'InformationReceived',
      '456'
    );

    component.departmentReason.set(
      'Vehicle assessment approved'
    );

    component.applyDepartmentAction(
      'Approve',
      '456'
    );

    expect(component.claim()?.status)
      .toBe('Resolved');
  });
});