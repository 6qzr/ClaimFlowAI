import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface ClaimDocument {
  id: string;
  documentTypeCode: string;
  status: string;
  // Why it has this status, in plain words (BR-DOC-03).
  reason: string | null;
}

// One line of the combined checklist (BR-DOC-01). alternative is another document type that
// completes the line as well, for "incident or police report".
export interface ChecklistItem {
  documentTypeCode: string;
  alternative: string | null;
  minFiles: number;
  maxFiles: number;
  complete: boolean;
  documents: ClaimDocument[];
}

// The answer to a submitted claim (BR-WF-01).
export interface Receipt {
  reference: string;
  status: string;
  submittedAt: string;
  // True when documents were missing and a supervisor decides (BR-DOC-04).
  exceptionRequested: boolean;
}

// Calls the document API. Promises, because chat steps are Promise-based.
@Injectable({ providedIn: 'root' })
export class DocumentApi {
  private readonly http = inject(HttpClient);
  private readonly documents = `${environment.apiBaseUrl}/api/documents`;

  checklist(claimId: string, categories: string[]): Promise<ChecklistItem[]> {
    return firstValueFrom(
      this.http.get<ChecklistItem[]>(`${this.documents}/claims/${claimId}/checklist`, {
        params: { categories: categories.join(',') },
      }),
    );
  }

  // 400 with file_too_large or unsupported_file_type when the file is refused.
  upload(claimId: string, documentTypeCode: string, file: File): Promise<ClaimDocument> {
    const form = new FormData();
    form.append('documentTypeCode', documentTypeCode);
    form.append('file', file);
    return firstValueFrom(
      this.http.post<ClaimDocument>(`${this.documents}/claims/${claimId}/documents`, form),
    );
  }

  // The next version of a document that needs replacement.
  replace(documentId: string, file: File): Promise<ClaimDocument> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(
      this.http.post<ClaimDocument>(`${this.documents}/${documentId}/files`, form),
    );
  }

  // Safe to repeat: a claim that is already submitted gives the same receipt. The reason is for
  // missing documents; empty when there are none.
  submit(claimId: string, reason: string): Promise<Receipt> {
    return firstValueFrom(
      this.http.post<Receipt>(`${this.documents}/claims/${claimId}/submission`, {
        exceptionRequested: reason !== '',
        exceptionReason: reason || null,
      }),
    );
  }
}
