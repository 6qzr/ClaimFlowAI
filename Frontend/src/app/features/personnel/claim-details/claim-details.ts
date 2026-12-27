import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { PersonnelApi, PersonnelClaimDetails } from '../personnel-api';

@Component({
  selector: 'app-claim-details',
  imports: [RouterLink],
  templateUrl: './claim-details.html',
  styleUrl: './claim-details.css'
})
export class ClaimDetails implements OnInit {

  private route = inject(ActivatedRoute);
  private api = inject(PersonnelApi);

  claim = signal<PersonnelClaimDetails | null>(null);

  loading = signal(true);
  error = signal('');

  scenario = 'supervisor';
  realMode = false;

  ngOnInit(): void {
    const reference =
      this.route.snapshot.paramMap.get('reference') || '';

    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario') || 'supervisor';

    this.realMode =
      this.route.snapshot.queryParamMap.get('mode') === 'real';

    if (this.realMode && !this.api.staffSession()) {
      this.error.set('Please sign in from the dashboard.');
      this.loading.set(false);
      return;
    }

    const request = this.realMode
      ? this.api.getRealClaimDetails(reference)
      : this.api.getClaimDetails(reference, this.scenario);

    request.subscribe({
      next: (data) => {
        this.claim.set(data);
        this.loading.set(false);
      },
      error: (error) => {
        this.loading.set(false);

        if (this.realMode && error.status === 401) {
          this.api.clearSession();
          this.error.set('Session expired. Please sign in again.');
          return;
        }

        this.error.set('Unable to load claim details.');
      }
    });
  }
}