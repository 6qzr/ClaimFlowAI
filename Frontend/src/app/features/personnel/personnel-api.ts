import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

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

@Injectable({
  providedIn: 'root'
})
export class PersonnelApi {

  private http = inject(HttpClient);

  private url = `${environment.apiBaseUrl}/api/personnel/demo`;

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
}