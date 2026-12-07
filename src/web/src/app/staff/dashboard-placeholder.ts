import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { StaffSession } from './staff-session';

/** Stands in for a role's dashboard until its owner builds it (Day 4 UI shells). */
@Component({
  selector: 'app-dashboard-placeholder',
  template: `
    <main class="dash">
      <header>
        <h1>{{ data['title'] }}</h1>
        <button type="button" (click)="signOut()">Sign out</button>
      </header>
      <p>Owner: {{ data['owner'] }}. This area is replaced by the owner's dashboard.</p>
    </main>
  `,
  styles: `
    .dash { max-width: 960px; margin: 24px auto; font-family: system-ui, sans-serif; }
    header { display: flex; justify-content: space-between; align-items: center; }
  `,
})
export class DashboardPlaceholder {
  protected readonly data = inject(ActivatedRoute).snapshot.data;
  private readonly session = inject(StaffSession);
  private readonly router = inject(Router);

  protected signOut(): void {
    this.session.signOut();
    void this.router.navigateByUrl('/staff/login');
  }
}
