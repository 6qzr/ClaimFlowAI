import { Component, inject, isDevMode } from '@angular/core';
import { Router } from '@angular/router';
import { DASHBOARD_PATH, StaffRole, StaffSession } from './staff-session';

/** The separate staff login (design D8). Not linked from the customer chat. */
@Component({
  selector: 'app-staff-login',
  template: `
    <main class="login">
      <h1>Aman Insurance · Staff sign-in</h1>
      <p>Sign-in with your staff account arrives with the shared token service (task 2.7).</p>

      @if (devMode) {
        <section>
          <h2>Development sign-in</h2>
          <p>No password: for building the dashboards until real sign-in exists.</p>
          @for (r of roles; track r) {
            <button type="button" (click)="signIn(r)">{{ r }}</button>
          }
        </section>
      }
    </main>
  `,
  styles: `
    .login { max-width: 480px; margin: 48px auto; font-family: system-ui, sans-serif; }
    h1 { font-size: 1.2rem; }
    section { border: 1px dashed #c4cbd3; border-radius: 8px; padding: 12px 16px; }
    button { display: block; margin: 8px 0; padding: 8px 12px; cursor: pointer; }
  `,
})
export class StaffLogin {
  private readonly session = inject(StaffSession);
  private readonly router = inject(Router);

  protected readonly devMode = isDevMode();
  protected readonly roles = Object.keys(DASHBOARD_PATH) as StaffRole[];

  protected signIn(role: StaffRole): void {
    this.session.signIn(role);
    void this.router.navigateByUrl(DASHBOARD_PATH[role]);
  }
}
