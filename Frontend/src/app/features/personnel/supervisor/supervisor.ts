import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { PersonnelApi, PersonnelQueueItem } from '../personnel-api';

@Component({
  selector: 'app-supervisor',
  imports: [RouterLink, FormsModule],
  templateUrl: './supervisor.html',
  styleUrl: '../personnel-dashboard.css'
})
export class Supervisor implements OnInit {

  private api = inject(PersonnelApi);
  private route = inject(ActivatedRoute);

  realMode =
    this.route.snapshot.queryParamMap.get('mode') === 'real';

  scenario = 'supervisor';

  claims = signal<PersonnelQueueItem[]>([]);
  readonly receivedCount = computed(() =>
    this.claims().filter(
      claim => claim.status === 'Received'
    ).length
  );

  readonly reviewCount = computed(() =>
    this.claims().filter(
      claim => claim.status === 'SupervisorReview'
    ).length
  );
  loading = signal(false);
  loggingIn = signal(false);
  error = signal('');

  username = '';
  password = '';

  // Check whether the staff member is signed in.
  isSignedIn() {
    return !this.realMode || !!this.api.staffSession();
  }

  ngOnInit(): void {

    // Select the supervisor demo scenario
    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario') === 'senior'
        ? 'senior'
        : 'supervisor';

    if (this.isSignedIn()) {
      this.loadQueue();
    }
  }

  // Sign in using real staff credentials.
  login(): void {
    if (!this.username || !this.password || this.loggingIn()) {
      return;
    }

    this.error.set('');
    this.loggingIn.set(true);

    const password = this.password;
    this.password = '';

    this.api.login(this.username, password).subscribe({

      next: (staff) => {
        this.loggingIn.set(false);

        if (!['supervisor', 'senior-supervisor'].includes(staff.role)) {
          this.api.clearSession();
          this.error.set('Supervisor access is required.');
          return;
        }

        this.loadQueue();
      },

      error: () => {
        this.loggingIn.set(false);
        this.error.set('Unable to sign in. Check your credentials.');
      }
    });
  }

  // Get the selected supervisor queue
  loadQueue(): void {

    this.loading.set(true);
    this.error.set('');
    this.claims.set([]);

    const request = this.realMode
      ? this.api.getRealQueue()
      : this.api.getQueue(this.scenario);

    request.subscribe({

      next: (data) => {
        this.claims.set(data);
        this.loading.set(false);
      },

      error: (error) => {
        this.loading.set(false);

        if (this.realMode && error.status === 401) {
          this.api.clearSession();
          this.error.set('Session expired. Please sign in again.');
          return;
        }

        this.error.set('Unable to load claims.');
      }
    });
  }
}