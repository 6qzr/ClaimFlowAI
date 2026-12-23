import { Injectable } from '@angular/core';

// The draft the conversation is working on, for the steps after the incident step (components,
// later documents). The incident step sets it when it creates or opens a draft.
@Injectable({ providedIn: 'root' })
export class CurrentDraft {
  id = '';
  // The components already saved on the draft, so a resumed report shows them again.
  components: string[] = [];

  set(id: string, components: string[] = []): void {
    this.id = id;
    this.components = components;
  }
}
