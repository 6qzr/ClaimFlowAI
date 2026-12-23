import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Department } from './department';
import { PersonnelApi } from '../personnel-api';

describe('Department', () => {

  beforeEach(async () => {

    await TestBed.configureTestingModule({
      imports: [Department],

      providers: [
        provideRouter([]),

        {
          provide: PersonnelApi,

          useValue: {
            getQueue: () => of([
              {
                claimId: '125',
                componentId: '456',
                claimReference: 'AMN-2026-000125',
                componentName: 'Own vehicle damage',
                status: 'InDepartment',
                departmentCode: 'vehicle_assessment'
              }
            ])
          }
        }
      ]
    }).compileComponents();
  });

  // Test 1: Create department component
  it('should create the component', () => {

    const fixture = TestBed.createComponent(Department);

    fixture.detectChanges();

    expect(fixture.componentInstance).toBeTruthy();
  });

  // Test 2: Display assigned component and details link
  it('should display department components', () => {

    const fixture = TestBed.createComponent(Department);

    fixture.detectChanges();

    const component = fixture.componentInstance;
    const page = fixture.nativeElement as HTMLElement;

    expect(component.components().length).toBe(1);

    expect(page.textContent).toContain('AMN-2026-000125');
    expect(page.textContent).toContain('Own vehicle damage');
    expect(page.textContent).toContain('InDepartment');
    expect(page.textContent).toContain('Open');

    expect(page.querySelector('a')?.getAttribute('href'))
      .toContain('/personnel/claims/AMN-2026-000125?scenario=department');
  });
});