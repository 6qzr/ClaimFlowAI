import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

// Sign-in details (docs/design/t1-identity-contracts.md).
// Option A: mobile + licence number. Option B: policy number only.
export interface StartRequest {
  method: 'A' | 'B';
  mobile?: string;
  licenceNumber?: string;
  policyNumber?: string;
}

// The code is never in the answer: the API "sends it by SMS" (the API log in development).
export interface Challenge {
  challengeId: string;
  maskedMobile: string;
  expiresAt: string;
}

export interface SignedIn {
  token: string;
  role: string;
  expiresAt: string;
}

export interface PolicySummary {
  id: string;
  policyNumber: string;
  productCode: string;
  status: string;
}

// Calls T1's identity API. Promises, because chat steps are Promise-based.
// Every failure of start or confirm is a 400 with the same message (BR-ID-03); a lockout is 429.
@Injectable({ providedIn: 'root' })
export class IdentityApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/api/identity`;

  start(request: StartRequest): Promise<Challenge> {
    return firstValueFrom(this.http.post<Challenge>(`${this.base}/verification/start`, request));
  }

  confirm(challengeId: string, code: string): Promise<SignedIn> {
    return firstValueFrom(
      this.http.post<SignedIn>(`${this.base}/verification/confirm`, { challengeId, code }),
    );
  }

  // The policies this session may see (the interceptor adds the token).
  policies(): Promise<PolicySummary[]> {
    return firstValueFrom(this.http.get<PolicySummary[]>(`${this.base}/policies`));
  }
}
