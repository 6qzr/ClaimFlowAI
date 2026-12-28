import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';

import { Department } from './department';
import {
  PersonnelApi,
  PersonnelLoginResponse
} from '../personnel-api';

describe('Department Real Mode', () => {

  let session: PersonnelLoginResponse | null;
  let role: string;
  let realCalls: number;
  let demoCalls: number;

  beforeEach(async () => {

    session = null;
    role = 'department-officer';
    realCalls = 0;
    demoCalls = 0;

    await TestBed.configureTestingModule({

      imports: [Department],

      providers: [

        provideRouter([
          {
            path: 'personnel/department',
            component: Department
          }
        ]),

        {
          provide: PersonnelApi,

          useValue: {

            staffSession: () => session,

            login: () => {

              session = {
                token: 'test-token',
                staffId: '123',
                displayName: 'Test Staff',
                role: role,
                departmentCode: 'vehicle_assessment',
                expiresAt: '2099-01-01'
              };

              return of(session);
            },

            clearSession: () => {
              session = null;
            },

            getQueue: () => {

              demoCalls++;

              return of([]);
            },

            getRealQueue: () => {

              realCalls++;

              return of([
                {
                  claimId: '123',
                  componentId: '456',
                  claimReference: 'AMN-2026-000001',
                  componentName: 'Own vehicle damage',
                  status: 'InDepartment',
                  departmentCode: 'vehicle_assessment'
                }
              ]);
            }
          }
        }
      ]

    }).compileComponents();
  });

  async function openDepartment() {

    const harness =
      await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(
      '/personnel/department?mode=real',
      Department
    );

    return { harness, component };
  }

  // Test 1: Require staff sign-in.
  it('should require department sign in', async () => {

    const { harness } = await openDepartment();

    expect(harness.routeNativeElement?.textContent)
      .toContain('Department Staff Sign In');

    expect(realCalls).toBe(0);
    expect(demoCalls).toBe(0);
  });

  // Test 2: Load real assigned components.
  it('should load the real department queue', async () => {

    const { harness, component } =
      await openDepartment();

    component.username = 'test-officer';
    component.password = 'test-password';

    component.login();

    harness.detectChanges();

    expect(component.isSignedIn()).toBe(true);
    expect(component.components().length).toBe(1);

    expect(realCalls).toBe(1);
    expect(demoCalls).toBe(0);

    expect(harness.routeNativeElement?.textContent)
      .toContain('Own vehicle damage');

    expect(harness.routeNativeElement?.textContent)
      .toContain('InDepartment');

    const link = harness.routeNativeElement
      ?.querySelector('a')
      ?.getAttribute('href');

    expect(link).toContain('mode=real');
    expect(link).toContain('scenario=department');
  });

  // Test 3: Reject a different staff role.
  it('should reject supervisors', async () => {

    role = 'supervisor';

    const { component } = await openDepartment();

    component.username = 'test-supervisor';
    component.password = 'test-password';

    component.login();

    expect(component.isSignedIn()).toBe(false);

    expect(component.error())
      .toBe('Department officer access is required.');

    expect(session).toBeNull();

    expect(realCalls).toBe(0);
  });
});