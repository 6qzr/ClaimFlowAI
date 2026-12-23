import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';
import { ClaimDetails } from './claim-details';
import { PersonnelApi } from '../personnel-api';

describe('ClaimDetails', () => {

  beforeEach(async () => {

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
            getClaimDetails: (reference: string) => {

              if (reference === 'UNKNOWN') {
                return throwError(() => new Error('Not found'));
              }

              return of({
                claimId: '123',
                claimReference: 'AMN-2026-000123',
                status: 'Received',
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
              });
            }
          }
        }
      ]
    }).compileComponents();
  });

  // Test 1: Check that the component is created
  it('should create', async () => {

    const harness = await RouterTestingHarness.create();

    const component = await harness.navigateByUrl(
      '/personnel/claims/AMN-2026-000123?scenario=supervisor',
      ClaimDetails
    );

    expect(component).toBeTruthy();
  });

  // Test 2: Check claim details and documents
  it('should display claim details and documents', async () => {

    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl(
      '/personnel/claims/AMN-2026-000123?scenario=supervisor',
      ClaimDetails
    );

    const page = harness.routeNativeElement;

    expect(page?.textContent).toContain('AMN-2026-000123');
    expect(page?.textContent).toContain('Muscat');
    expect(page?.textContent).toContain('Own vehicle damage');
    expect(page?.textContent).toContain('Police report');
    expect(page?.textContent).toContain('AcceptedForIntake');
  });

  // Test 3: Check error message for an unknown claim
  it('should display an error when claim is not found', async () => {

    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl(
      '/personnel/claims/UNKNOWN?scenario=supervisor',
      ClaimDetails
    );

    expect(harness.routeNativeElement?.textContent)
      .toContain('Unable to load claim details.');
  });

});