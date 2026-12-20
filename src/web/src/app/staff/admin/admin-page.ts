import { Component, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';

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
    <button (click)="sendEvent()">Send claim.submitted</button>
    <pre>{{ eventResult() }}</pre>
  `,
})
export class AdminPage {
  private http = inject(HttpClient);

  settings = signal<{ key: string; value: string }[]>([]);
  message = signal('');
  eventResult = signal('');

  constructor() {
    this.http.get<{ key: string; value: string }[]>('/api/admin/settings')
      .subscribe((data) => this.settings.set(data));
  }

  save(key: string, value: string) {
    this.http.put('/api/admin/settings/' + key, { value: value }).subscribe({
      next: () => this.message.set('Saved.'),
      error: () => this.message.set('Could not save.'),
    });
  }

  sendEvent() {
    this.http.post('/api/admin/events', { type: 'claim.submitted', claimId: crypto.randomUUID() })
      .subscribe((data) => this.eventResult.set(JSON.stringify(data)));
  }
}