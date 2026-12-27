import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  PersonnelApi,
  PersonnelClaimDetails,
  PersonnelTransitionAction
} from '../personnel-api';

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
  saving = signal(false);

  error = signal('');
  actionError = signal('');
  success = signal('');

  reason = signal('');

  scenario = 'supervisor';
  realMode = false;

  private reference = '';

  ngOnInit(): void {

    // Get claim information from the URL
    this.reference =
      this.route.snapshot.paramMap.get('reference') || '';

    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario') || 'supervisor';

    this.realMode =
      this.route.snapshot.queryParamMap.get('mode') === 'real';

    this.loadClaim();
  }

  // Load the latest claim details
  loadClaim(): void {

    this.loading.set(true);
    this.error.set('');

    if (this.realMode && !this.api.staffSession()) {
      this.claim.set(null);
      this.error.set('Please sign in from the dashboard.');
      this.loading.set(false);
      return;
    }

    const request = this.realMode
      ? this.api.getRealClaimDetails(this.reference)
      : this.api.getClaimDetails(
          this.reference, this.scenario
        );

    request.subscribe({

      next: (data) => {
        this.claim.set(data);
        this.loading.set(false);
      },

      error: (error) => {

        this.claim.set(null);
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

  // Check the selected demo staff role
  isSupervisor(): boolean {

    return !this.realMode &&
           (this.scenario === 'supervisor' ||
            this.scenario === 'senior');
  }

  // Check if any supervisor action is available
  hasAvailableActions(): boolean {

    const item = this.claim();

    if (!item || !this.isSupervisor()) {
      return false;
    }

    return item.status === 'Received' ||
           item.status === 'SupervisorReview' ||
           (
             item.status === 'DepartmentalProcessing' &&
             item.components.some(
               c => c.status === 'PendingRouting'
             )
           );
  }

  // Check whether actions can be submitted
  actionDisabled(): boolean {

    return this.realMode ||
           this.loading() ||
           this.saving() ||
           !this.reason().trim();
  }

  // Execute a supervisor action
  applyAction(
    action: PersonnelTransitionAction,
    componentId?: string
  ): void {

    if (this.realMode ||
        !this.claim() ||
        !this.isSupervisor() ||
        this.actionDisabled()) {
      return;
    }

    this.saving.set(true);
    this.actionError.set('');
    this.success.set('');

    this.api.applyTransition(
      this.reference,
      this.scenario,
      {
        action: action,
        reason: this.reason().trim()
      },
      componentId
    ).subscribe({

      next: (result) => {

        this.saving.set(false);
        this.reason.set('');

        // Escalated claims move to the senior supervisor
        if (result.action === 'Escalate' &&
            this.scenario === 'supervisor') {

          this.claim.set(null);

          this.success.set(
            'Claim escalated to the senior supervisor.'
          );

          return;
        }

        this.success.set('Action completed successfully.');

        // Reload the updated claim details
        this.loadClaim();
      },

      error: (response) => {

        this.saving.set(false);

        this.actionError.set(
          response.error?.title ||
          'Unable to complete the action.'
        );
      }
    });
  }
}