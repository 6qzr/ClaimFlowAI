import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { tap } from 'rxjs';

// Component information
export interface PersonnelComponent {
  componentId: string;
  name: string;
  status: string;
}

// Document information
export interface PersonnelEvidence {
  name: string;
  fileName: string;
  status: string;
  reason: string;
}

// Claim details
export interface PersonnelClaimDetails {
  claimId: string;
  claimReference: string;
  status: string;
  incidentDate: string;
  location: string;
  description: string;
  isEscalated: boolean;
  components: PersonnelComponent[];
  documents: PersonnelEvidence[];
}

// Queue information
export interface PersonnelQueueItem {
  claimId: string;
  componentId: string | null;
  claimReference: string;
  componentName: string | null;
  status: string;
  departmentCode: string | null;
}

// Staff login response
export interface PersonnelLoginResponse {
  token: string;
  staffId: string;
  displayName: string;
  role: string;
  departmentCode: string | null;
  expiresAt: string;
}

// Available supervisor actions
export type PersonnelTransitionAction =
  | 'StartReview'
  | 'Forward'
  | 'Return'
  | 'Escalate'
  | 'CloseClaim';

// Transition request
export interface PersonnelTransitionRequest {
  action: PersonnelTransitionAction;
  reason: string;
}

// Transition response
export interface PersonnelTransitionResponse {
  claimId: string;
  componentId: string | null;
  claimReference: string;
  action: PersonnelTransitionAction;
  claimStatus: string;
  componentStatus: string | null;
  departmentCode: string | null;
  isEscalated: boolean;
}
export type DepartmentDecisionAction =
  | 'Approve'
  | 'Reject'
  | 'RequestInformation'
  | 'InformationReceived'
  | 'CloseComponent';

export interface DepartmentDecisionRequest {
  action: DepartmentDecisionAction;
  reason: string;
}

export interface DepartmentDecisionResponse {
  claimId: string;
  componentId: string;
  claimReference: string;
  claimStatus: string;
  componentStatus: string;
  departmentCode: string;
  action: DepartmentDecisionAction;
}
@Injectable({
  providedIn: 'root'
})
export class PersonnelApi {

  private http = inject(HttpClient);

  private url =
    `${environment.apiBaseUrl}/api/personnel/demo`;

  private realUrl =
    `${environment.apiBaseUrl}/api/personnel`;

  private session =
    signal<PersonnelLoginResponse | null>(null);

  readonly staffSession = this.session.asReadonly();

  // Get the selected claim details
  getClaimDetails(reference: string, scenario: string) {
    return this.http.get<PersonnelClaimDetails>(
      `${this.url}/claims/${encodeURIComponent(reference)}`,
      {
        params: { scenario: scenario }
      }
    );
  }

  // Get the staff work queue
  getQueue(scenario: string) {
    return this.http.get<PersonnelQueueItem[]>(
      `${this.url}/queue`,
      {
        params: { scenario: scenario }
      }
    );
  }

  // Perform a supervisor workflow action
  applyTransition(
    reference: string,
    scenario: string,
    request: PersonnelTransitionRequest,
    componentId?: string
  ) {
    const params: Record<string, string> = { scenario };

    if (componentId) {
      params['componentId'] = componentId;
    }

    return this.http.post<PersonnelTransitionResponse>(
      `${this.url}/claims/${encodeURIComponent(reference)}/transitions`,
      request,
      { params }
    );
  }

  // Sign in using real staff credentials.
  login(username: string, password: string) {
    this.session.set(null);

    return this.http.post<PersonnelLoginResponse>(
      `${this.realUrl}/login`,
      { username, password }
    ).pipe(
      tap(result => this.session.set(result))
    );
  }

  // Get real assigned claims.
  getRealQueue() {
    return this.http.get<PersonnelQueueItem[]>(
      `${this.realUrl}/queue`,
      {
        headers: this.staffHeaders()
      }
    );
  }
  // Get real claim details.
  getRealClaimDetails(reference: string) {
    return this.http.get<PersonnelClaimDetails>(
      `${this.realUrl}/claims/${encodeURIComponent(reference)}`,
      {
        headers: this.staffHeaders()
      }
    );
  }
   // Get claim details scoped to the officer's department.
  getRealDepartmentClaimDetails(reference: string) {

    return this.http.get<PersonnelClaimDetails>(
      `${this.realUrl}/department/claims/${encodeURIComponent(reference)}`,
      {
        headers: this.staffHeaders()
      }
    );
  }

  // Perform a workflow action on a real claim.
  applyRealTransition(
    reference: string,
    request: PersonnelTransitionRequest,
    componentId?: string
  ) {

    const params: Record<string, string> = {};

    if (componentId) {
      params['componentId'] = componentId;
    }

    return this.http.post<PersonnelTransitionResponse>(
      `${this.realUrl}/claims/${encodeURIComponent(reference)}/transitions`,
      request,
      {
        params,
        headers: this.staffHeaders()
      }
    );
  }
  // Perform a real department workflow action.
applyDepartmentDecision(
  componentId: string,
  request: DepartmentDecisionRequest
) {
  return this.http.post<DepartmentDecisionResponse>(
    `${this.realUrl}/components/${encodeURIComponent(componentId)}/transitions`,
    request,
    {
      headers: this.staffHeaders()
    }
  );
}

  // Attach the staff token to protected requests.
  private staffHeaders() {

    return {
      Authorization: `Bearer ${this.session()?.token ?? ''}`
    };
  }

  clearSession() {

    this.session.set(null);
  }
}