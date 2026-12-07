import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { routes } from './app.routes';
import { StaffSession } from './staff/staff-session';

describe('Entry points (design D8)', () => {
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
    router = TestBed.inject(Router);
  });

  it('opens a staff dashboard only for its own role', async () => {
    TestBed.inject(StaffSession).signIn('department-officer');

    await router.navigateByUrl('/staff/department');
    expect(router.url).toBe('/staff/department');

    await router.navigateByUrl('/staff/admin');
    expect(router.url).toBe('/staff/login');
  });

  it('sends a visitor without a staff session to the staff login', async () => {
    await router.navigateByUrl('/staff/supervisor');

    expect(router.url).toBe('/staff/login');
  });
});
