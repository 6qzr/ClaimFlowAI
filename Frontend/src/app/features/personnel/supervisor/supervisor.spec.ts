import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Supervisor } from './supervisor';
import { PersonnelApi } from '../personnel-api';

describe('Supervisor', () => {

  beforeEach(async () => {

    await TestBed.configureTestingModule({
      imports: [Supervisor],

      providers: [
        provideRouter([]),

        {
          provide: PersonnelApi,

          useValue: {
            getQueue: () => of([
              {
                claimId: '123',
                componentId: null,
                claimReference: 'AMN-2026-000123',
                componentName: null,
                status: 'Received',
                departmentCode: null
              }
            ])
          }
        }
      ]
    }).compileComponents();
  });

  // Test 1: Create supervisor component
  it('should create the component', () => {

    const fixture = TestBed.createComponent(Supervisor);

    fixture.detectChanges();

    expect(fixture.componentInstance).toBeTruthy();
  });

  // Test 2: Display assigned claim and details link
  it('should display assigned claims', () => {

    const fixture = TestBed.createComponent(Supervisor);

    fixture.detectChanges();

    const component = fixture.componentInstance;
    const page = fixture.nativeElement as HTMLElement;

    expect(component.claims().length).toBe(1);

    expect(page.textContent).toContain('AMN-2026-000123');
    expect(page.textContent).toContain('Received');
    expect(page.textContent).toContain('Open');

    expect(page.querySelector('a')?.getAttribute('href'))
      .toContain('/personnel/claims/AMN-2026-000123?scenario=supervisor');
  });
});