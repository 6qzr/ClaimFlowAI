import { Injectable } from '@angular/core';

// Where the chat goes once the customer is signed in. The welcome step remembers the choice
// ("Report an incident" -> 'incident'); the sign-in step takes it after the code is confirmed.
// Same idea as DraftToResume: ChatReply.next is only an id, so two steps share this service.
@Injectable({ providedIn: 'root' })
export class AfterSignIn {
  private next = 'incident';

  set(stepId: string): void {
    this.next = stepId;
  }

  // Hands the choice over once; without one, reporting an incident is the default.
  take(): string {
    const stepId = this.next;
    this.next = 'incident';
    return stepId;
  }
}
