import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PersonnelApi, PersonnelQueueItem } from '../personnel-api';

@Component({
  selector: 'app-supervisor',
  imports: [RouterLink],
  templateUrl: './supervisor.html',
  styleUrl: './supervisor.css'
})
export class Supervisor implements OnInit {

  private api = inject(PersonnelApi);

  claims = signal<PersonnelQueueItem[]>([]);
  loading = signal(true);
  error = signal('');

  ngOnInit(): void {

    // Get claims assigned to the supervisor
    this.api.getQueue('supervisor').subscribe({
      next: (data) => {
        this.claims.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load claims.');
        this.loading.set(false);
      }
    });
  }
}