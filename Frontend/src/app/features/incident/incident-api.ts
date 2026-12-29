import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

// The draft as the API returns it (docs/design/t2-incident-contracts.md).
export interface Draft {
  id: string;
  status: string;
  policyId: string | null;
  // Why a person must check the policy (BR-POL-03, BR-POL-05); null when it was in force.
  policyFlag?: string | null;
  facts: { name: FactName; value: string | null; state: string }[];
  // Category codes of the confirmed components (BR-INC-04).
  components?: string[];
  // The car it happened to; null until the customer has said.
  vehicleId?: string | null;
}

// A car the customer may see, from T1's GET /api/identity/vehicles.
export interface Vehicle {
  id: string;
  plateNumber: string;
  make: string;
  model: string;
}

// A category the customer can choose as a component.
export interface Category {
  code: string;
  name: string;
}

// One open draft in the "Continue my report" list. description is null until the customer gives one.
export interface DraftSummary {
  id: string;
  lastActivityAt: string;
  description: string | null;
}

// One of the customer's own open claims that may be the same incident (BR-INC-05).
// reference is null while it is still a draft; incidentDate is YYYY-MM-DD.
export interface PossibleDuplicate {
  id: string;
  status: string;
  reference: string | null;
  incidentDate: string;
  description: string | null;
}

// What the policy on the incident date may not cover (BR-COV-02). productCode is null when it
// isn't known yet; notCovered holds category codes and is then empty.
export interface Coverage {
  productCode: string | null;
  notCovered: string[];
}

// BR-INC-08: the AI's advice. available is false when the AI couldn't answer.
export interface ComponentSuggestions {
  available: boolean;
  suggestions: { code: string; name: string; confidence: number }[];
}

// The facts BR-INC-06 needs before the customer can leave the draft.
export type FactName = 'incident_date' | 'location' | 'description';

// Calls the incident draft API. Promises, because chat steps are Promise-based.
// The auth interceptor adds the session token; the API answers 401 without one.
@Injectable({ providedIn: 'root' })
export class IncidentApi {
  private readonly http = inject(HttpClient);
  private readonly drafts = `${environment.apiBaseUrl}/api/incidents/drafts`;

  createDraft(): Promise<Draft> {
    return firstValueFrom(this.http.post<Draft>(this.drafts, null));
  }

  // The customer's open drafts, most recently active first. Expired drafts are left out (BR-INC-01).
  listDrafts(): Promise<DraftSummary[]> {
    return firstValueFrom(this.http.get<DraftSummary[]>(this.drafts));
  }

  // One draft with its facts. 404 when it has expired or isn't this customer's.
  getDraft(draftId: string): Promise<Draft> {
    return firstValueFrom(this.http.get<Draft>(`${this.drafts}/${draftId}`));
  }

  // Keeps the customer's words in the draft's conversation.
  addMessage(draftId: string, text: string): Promise<Draft> {
    return firstValueFrom(this.http.post<Draft>(`${this.drafts}/${draftId}/messages`, { text }));
  }

  // T5's switched-on categories, "Other / uncertain" last.
  listCategories(): Promise<Category[]> {
    return firstValueFrom(this.http.get<Category[]>(`${environment.apiBaseUrl}/api/incidents/categories`));
  }

  // The full list of components; it replaces the previous one. 400 when empty or unknown.
  setComponents(draftId: string, categoryCodes: string[]): Promise<Draft> {
    return firstValueFrom(this.http.put<Draft>(`${this.drafts}/${draftId}/components`, { categoryCodes }));
  }

  // The customer's own open claims on the same car within 2 days of this draft's date (BR-INC-05).
  possibleDuplicates(draftId: string): Promise<PossibleDuplicate[]> {
    return firstValueFrom(this.http.get<PossibleDuplicate[]>(`${this.drafts}/${draftId}/possible-duplicates`));
  }

  // Which categories the AI thinks fit the description (BR-INC-08). Advice only.
  suggestComponents(draftId: string): Promise<ComponentSuggestions> {
    return firstValueFrom(this.http.post<ComponentSuggestions>(`${this.drafts}/${draftId}/component-suggestions`, {}));
  }

  // The chosen components the policy on the incident date may not cover (BR-COV-06).
  coverage(draftId: string): Promise<Coverage> {
    return firstValueFrom(this.http.get<Coverage>(`${this.drafts}/${draftId}/coverage`));
  }

  // T1's list of the cars this session may see (BR-ID-06).
  listVehicles(): Promise<Vehicle[]> {
    return firstValueFrom(this.http.get<Vehicle[]>(`${environment.apiBaseUrl}/api/identity/vehicles`));
  }

  // Which car it was. After Option A the server also picks the policy covering it that day.
  setVehicle(draftId: string, vehicleId: string): Promise<Draft> {
    return firstValueFrom(this.http.put<Draft>(`${this.drafts}/${draftId}/vehicle`, { vehicleId }));
  }

  setFact(draftId: string, name: FactName, value: string): Promise<Draft> {
    return firstValueFrom(this.http.put<Draft>(`${this.drafts}/${draftId}/facts/${name}`, { value }));
  }
}
