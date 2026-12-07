import { Injectable, signal } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { inject } from '@angular/core';

/** Staff roles that have a dashboard (design D8). The senior supervisor's is not decided yet. */
export type StaffRole = 'supervisor' | 'department-officer' | 'administrator' | 'management-viewer';

export const DASHBOARD_PATH: Record<StaffRole, string> = {
  supervisor: '/staff/supervisor',
  'department-officer': '/staff/department',
  administrator: '/staff/admin',
  'management-viewer': '/staff/management',
};

/**
 * The signed-in staff member. Real sign-in uses the shared token service (task 2.7, T4 sets
 * up the signing key); until then the login page offers a development sign-in.
 */
@Injectable({ providedIn: 'root' })
export class StaffSession {
  readonly role = signal<StaffRole | null>(null);

  signIn(role: StaffRole): void {
    this.role.set(role);
  }

  signOut(): void {
    this.role.set(null);
  }
}

/** A dashboard opens only for its own role; anyone else is sent to the staff login. */
export function staffRole(role: StaffRole): CanMatchFn {
  return () =>
    inject(StaffSession).role() === role || inject(Router).parseUrl('/staff/login');
}
