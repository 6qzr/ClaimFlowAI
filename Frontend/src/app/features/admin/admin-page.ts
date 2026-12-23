import { Component, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-admin-page',
  template: `
    <h1>Administration</h1>
    <p>{{ message() }}</p>

    <h2>Settings</h2>
    @for (s of settings(); track s.key) {
      <div>
        {{ s.key }}
        <input #box [value]="s.value" />
        <button (click)="save(s.key, box.value)">Save</button>
      </div>
    }

    <h2>Test event</h2>
    <input #claim placeholder="Claim ID" aria-label="Claim ID" />
    <button (click)="sendEvent(claim.value)">Send claim.received</button>
    <pre>{{ eventResult() }}</pre>
  `,
})
export class AdminPage {
  private http = inject(HttpClient);
  private api = environment.apiBaseUrl + '/api/admin';

  settings = signal<{ key: string; value: string }[]>([]);
  message = signal('');
  eventResult = signal('');

  constructor() {
    this.http.get<{ key: string; value: string }[]>(this.api + '/settings')
      .subscribe((data) => this.settings.set(data));
  }

  save(key: string, value: string) {
    this.http.put(this.api + '/settings/' + key, { value: value }).subscribe({
      next: () => this.message.set('Saved.'),
      error: () => this.message.set('Could not save.'),
    });
  }

  sendEvent(claimId: string) {
    // Test box shortcut: "1" means claim 00000000-0000-0000-0000-000000000001
    if (/^[0-9]{1,12}$/.test(claimId)) {
      claimId = '00000000-0000-0000-0000-' + claimId.padStart(12, '0');
    }

    const event = { eventId: crypto.randomUUID(), type: 'claim.received', claimId: claimId };
    this.http.post(this.api + '/events', event).subscribe({
      next: (data) => this.eventResult.set(JSON.stringify(data)),
      error: () => this.eventResult.set('Could not send. Check the claim ID.'),
    });
  }
}
