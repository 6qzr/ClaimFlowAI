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

  ngOnInit(): void {

    // Get claim reference from the URL
    const reference =
      this.route.snapshot.paramMap.get('reference') || '';

    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario') || 'supervisor';

    // Get claim details from the API
    this.api.getClaimDetails(reference, this.scenario).subscribe({
      next: (data) => {
        this.claim.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Unable to load claim details.');
        this.loading.set(false);
      }
    });
  }
}