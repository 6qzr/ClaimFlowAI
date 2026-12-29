import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import {
  PersonnelApi,
  PersonnelClaimDetails,
  PersonnelComponent,
  PersonnelTransitionAction,
  DepartmentDecisionAction
} from '../personnel-api';

@Component({
  selector: 'app-claim-details',
  imports: [RouterLink],
  templateUrl: './claim-details.html',
  styleUrls: ['../personnel-dashboard.css','./claim-details.css']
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
  departmentReason = signal('');

  scenario = 'supervisor';
  realMode = false;

  private reference = '';

  ngOnInit(): void {

    this.reference =
      this.route.snapshot.paramMap.get('reference') || '';

    this.scenario =
      this.route.snapshot.queryParamMap.get('scenario')
      || 'supervisor';

    this.realMode =
      this.route.snapshot.queryParamMap.get('mode') === 'real';

    this.loadClaim();
  }

  // Identify real department mode.
  isRealDepartment(): boolean {

    return this.realMode &&
           this.scenario === 'department';
  }

  // Identify an authenticated department officer.
  isDepartmentOfficer(): boolean {

    return this.isRealDepartment() &&
      this.api.staffSession()?.role === 'department-officer';
  }

  // Load claim details.
  loadClaim(): void {

    this.loading.set(true);
    this.error.set('');
    this.claim.set(null);

    if (this.realMode && !this.api.staffSession()) {

      this.error.set(
        'Please sign in from the dashboard.'
      );

      this.loading.set(false);
      return;
    }

    const request = this.isRealDepartment()

      ? this.api.getRealDepartmentClaimDetails(
          this.reference
        )

      : this.realMode

        ? this.api.getRealClaimDetails(
            this.reference
          )

        : this.api.getClaimDetails(
            this.reference,
            this.scenario
          );

    request.subscribe({

      next: data => {

        this.claim.set(data);
        this.loading.set(false);
      },

      error: response => {

        this.claim.set(null);
        this.loading.set(false);

        if (this.realMode && response.status === 401) {

          this.api.clearSession();

          this.error.set(
            'Session expired. Please sign in again.'
          );

          return;
        }

        if (response.status === 403) {

          this.error.set(
            'You do not have access to this claim.'
          );

          return;
        }

        if (response.status === 404) {

          this.error.set(
            'Claim not found or unavailable.'
          );

          return;
        }

        this.error.set(
          'Unable to load claim details.'
        );
      }
    });
  }

  // Identify supervisor permissions.
  isSupervisor(): boolean {

    if (this.isRealDepartment()) {
      return false;
    }

    if (this.realMode) {

      const role = this.api.staffSession()?.role;

      return role === 'supervisor' ||
             role === 'senior-supervisor';
    }

    return this.scenario === 'supervisor' ||
           this.scenario === 'senior';
  }

  // Identify senior supervisor permissions.
  isSeniorSupervisor(): boolean {

    return this.realMode

      ? this.api.staffSession()?.role === 'senior-supervisor'

      : this.scenario === 'senior';
  }

  // Check whether a component can be forwarded.
  isReadyToForward(status: string): boolean {

    return this.realMode
      ? status === 'Confirmed'
      : status === 'PendingRouting';
  }

  // Check whether the master claim is ready for closure.
  canCloseClaim(): boolean {

    const item = this.claim();

    return this.realMode &&
           this.isSupervisor() &&
           !!item &&
           item.status === 'Resolved' &&
           item.components.length > 0 &&
           item.components.every(
             component => component.status === 'Closed'
           );
  }

  // Check available supervisor actions.
  hasAvailableActions(): boolean {

    const item = this.claim();

    if (!item || !this.isSupervisor()) {
      return false;
    }

    return this.canCloseClaim() ||

           item.status === 'Received' ||

           item.status === 'SupervisorReview' ||

           (
             item.status === 'DepartmentalProcessing' &&
             item.components.some(component =>
               this.isReadyToForward(component.status)
             )
           );
  }

  // Validate supervisor action input.
  actionDisabled(): boolean {

    return !this.isSupervisor() ||
           this.loading() ||
           this.saving() ||
           !this.reason().trim() ||
           this.reason().trim().length > 1000;
  }

 // Return valid department actions for a component.
departmentActions(
  component: PersonnelComponent
): DepartmentDecisionAction[] {

  const item = this.claim();

  if (!item || !this.isDepartmentOfficer()) {
    return [];
  }

  // Resume a component after information is received.
  if (
    (
      item.status === 'DepartmentalProcessing' ||
      item.status === 'AwaitingInformation'
    ) &&
    component.status === 'AwaitingInformation'
  ) {

    return ['InformationReceived'];
  }

  // Components that are not waiting can still be decided.
  if (
    item.status === 'DepartmentalProcessing' &&
    component.status === 'InDepartment'
  ) {

    return [
      'Approve',
      'Reject',
      'RequestInformation'
    ];
  }

  // Close components with a final decision.
  if (
    (
      item.status === 'DepartmentalProcessing' ||
      item.status === 'Resolved'
    ) &&
    (
      component.status === 'Approved' ||
      component.status === 'Rejected'
    )
  ) {

    return ['CloseComponent'];
  }

  return [];
}

  // Check whether department actions are available.
  hasDepartmentActions(): boolean {

    const item = this.claim();

    return !!item &&
           this.isDepartmentOfficer() &&
           item.components.some(component =>
             this.departmentActions(component).length > 0
           );
  }

  // Validate department action input.
  departmentActionDisabled(): boolean {

    return !this.isDepartmentOfficer() ||
           this.loading() ||
           this.saving() ||
           !this.departmentReason().trim() ||
           this.departmentReason().trim().length > 1000;
  }

  // Apply a department decision.
  applyDepartmentAction(
    action: DepartmentDecisionAction,
    componentId: string
  ): void {

    const item = this.claim();

    if (!item || this.departmentActionDisabled()) {
      return;
    }

    const component = item.components.find(
      c => c.componentId === componentId
    );

    if (
      !component ||
      !this.departmentActions(component).includes(action)
    ) {
      return;
    }

    this.saving.set(true);
    this.actionError.set('');
    this.success.set('');

    const request = {

      action: action,

      reason: this.departmentReason().trim()
    };

    this.api.applyDepartmentDecision(
      componentId,
      request
    ).subscribe({

      next: result => {

        this.saving.set(false);
        this.departmentReason.set('');

        this.success.set(
          `${result.action} completed successfully.`
        );

        // Completed assignments are removed from
        // the department worklist.
        if (
          result.action === 'CloseComponent' &&
          item.components.length === 1
        ) {

          this.claim.set(null);

          this.success.set(
            'Component closed successfully. Return to the dashboard.'
          );

          return;
        }

        this.loadClaim();
      },

      error: response => {

        this.handleActionError(response);
      }
    });
  }

  // Apply a supervisor workflow action.
  applyAction(
    action: PersonnelTransitionAction,
    componentId?: string
  ): void {

    if (
      !this.claim() ||
      !this.isSupervisor() ||
      this.actionDisabled()
    ) {

      return;
    }

    // Claim closure is available only in real mode.
    if (
      action === 'CloseClaim' &&
      (!this.canCloseClaim() || componentId)
    ) {
      return;
    }

    this.saving.set(true);
    this.actionError.set('');
    this.success.set('');

    const request = {

      action: action,

      reason: this.reason().trim()
    };

    const operation = this.realMode

      ? this.api.applyRealTransition(
          this.reference,
          request,
          componentId
        )

      : this.api.applyTransition(
          this.reference,
          this.scenario,
          request,
          componentId
        );

    operation.subscribe({

      next: result => {

        this.saving.set(false);
        this.reason.set('');

        if (
          result.action === 'Escalate' &&
          !this.isSeniorSupervisor()
        ) {

          this.claim.set(null);

          this.success.set(
            'Claim escalated to the senior supervisor.'
          );

          return;
        }

        if (result.action === 'CloseClaim') {

          this.claim.set(null);

          this.success.set(
            'Claim closed successfully. Return to the dashboard.'
          );

          return;
        }

        this.success.set(
          'Action completed successfully.'
        );

        this.loadClaim();
      },

      error: response => {

        this.handleActionError(response);
      }
    });
  }

  // Handle errors returned by workflow APIs.
  private handleActionError(response: {
    status?: number;
    error?: {
      message?: string;
      title?: string;
    };
  }): void {

    this.saving.set(false);

    if (this.realMode && response.status === 401) {

      this.api.clearSession();
      this.claim.set(null);

      this.actionError.set(
        'Session expired. Please sign in again.'
      );

      return;
    }

    if (response.status === 403) {

      this.actionError.set(
        'You are not authorized to perform this action.'
      );

      return;
    }

    if (response.status === 404) {

      this.actionError.set(
        'The claim or component is no longer available.'
      );

      return;
    }

    this.actionError.set(
      response.error?.message ||
      response.error?.title ||
      'Unable to complete the action.'
    );
  }
}