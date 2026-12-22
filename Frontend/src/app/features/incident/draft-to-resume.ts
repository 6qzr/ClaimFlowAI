import { Injectable } from '@angular/core';

// Carries the customer's choice from the "Continue my report" step to the incident step.
// Chat steps can't pass data through the shell (ChatReply.next is only an id), so the two
// steps share this small service instead.
@Injectable({ providedIn: 'root' })
export class DraftToResume {
  private draftId: string | null = null;

  choose(draftId: string | null): void {
    this.draftId = draftId;
  }

  // Hands the choice over once, so a later "Report an incident" starts a new draft.
  take(): string | null {
    const draftId = this.draftId;
    this.draftId = null;
    return draftId;
  }
}
