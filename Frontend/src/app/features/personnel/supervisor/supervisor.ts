import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { PersonnelApi, PersonnelQueueItem } from '../personnel-api';

@Component({
  selector: 'app-supervisor',
  imports: [RouterLink],
  templateUrl: './supervisor.html',
  styleUrl: './supervisor.css'
})
export class Supervisor implements OnInit {

  private api = inject(PersonnelApi);
  private route = inject(ActivatedRoute);

  claims = signal<PersonnelQueueItem[]>([]);
  loading = signal(true);
  error = signal('');

  scenario = 'supervisor';

  ngOnInit(): void {

    // Select the supervisor demo scenario
    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario') === 'senior'
        ? 'senior'
        : 'supervisor';

    // Get the selected supervisor queue
    this.api.getQueue(this.scenario).subscribe({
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