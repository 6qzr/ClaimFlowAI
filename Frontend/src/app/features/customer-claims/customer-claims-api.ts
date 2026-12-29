import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface CustomerClaimSummary {
  reference: string;
  status: string;
  submittedAt: string;
  requiresInformation: boolean;
}

export interface CustomerClaimHistory {
  status: string;
  changedAt: string;
}

export interface CustomerClaimDetails
  extends CustomerClaimSummary {
  history: CustomerClaimHistory[];
}

@Injectable({
  providedIn: 'root'
})
export class CustomerClaimsApi {

  private readonly http = inject(HttpClient);

  private readonly url =
    `${environment.apiBaseUrl}/api/customer/claims`;

  // Get the customer's submitted claims.
  listClaims(): Promise<CustomerClaimSummary[]> {

    return firstValueFrom(
      this.http.get<CustomerClaimSummary[]>(this.url)
    );
  }

  // Get the selected claim and status history.
  getClaim(reference: string): Promise<CustomerClaimDetails> {

    return firstValueFrom(
      this.http.get<CustomerClaimDetails>(
        `${this.url}/${encodeURIComponent(reference)}`
      )
    );
  }
}