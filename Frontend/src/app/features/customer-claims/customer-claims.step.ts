import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChatReply,
  ChatStep
} from '../chat/chat-step';

import {
  CustomerClaimsApi
} from './customer-claims-api';

import { CustomerSession } from '../../core/customer-session';
import { AfterSignIn } from '../identity/after-sign-in';

const BACK = 'Back to main menu';
const MY_CLAIMS = 'View my claims';

export class CustomerClaimsStep implements ChatStep {

  readonly id = 'customer-claims';

  private choices = new Map<string, string>();

  constructor(
    private readonly api = inject(CustomerClaimsApi),
    private readonly session = inject(CustomerSession),
    private readonly afterSignIn = inject(AfterSignIn)
  ) {}

  async start(): Promise<ChatReply> {

    this.choices.clear();

    if (!this.session.isSignedIn()) {
      return this.signIn();
    }

    try {

      const claims = await this.api.listClaims();

      if (claims.length === 0) {

        return {
          messages: [
            'You do not have any submitted claims yet.'
          ],
          quickReplies: [BACK]
        };
      }

      for (const claim of claims) {

        const label =
          `${claim.reference} — ${this.statusLabel(claim.status)}`;

        this.choices.set(label, claim.reference);
      }

      return {
        messages: [
          `You have ${claims.length} submitted claim(s).`,
          'Select a claim to view its status and history.'
        ],
        quickReplies: [
          ...this.choices.keys(),
          BACK
        ],
        equalReplies: true
      };

    } catch (error) {

      if (error instanceof HttpErrorResponse &&
          error.status === 401) {

        return this.signIn();
      }

      throw error;
    }
  }

  async handle(text: string): Promise<ChatReply> {

    const answer = text.trim().toLowerCase();

    if (answer === BACK.toLowerCase()) {

      this.choices.clear();

      return {
        messages: [],
        next: 'welcome'
      };
    }

    if (answer === MY_CLAIMS.toLowerCase()) {
      return this.start();
    }

    const selected = [...this.choices.entries()]
      .find(([label]) => label.toLowerCase() === answer);

    if (!selected) {

      return {
        messages: ['Please select one of your claims.'],
        quickReplies: [
          ...this.choices.keys(),
          BACK
        ]
      };
    }

    try {

      const claim = await this.api.getClaim(selected[1]);

      const messages = [
        `Claim reference: ${claim.reference}`,
        `Current status: ${this.statusLabel(claim.status)}`,
        `Submitted: ${this.formatDate(claim.submittedAt)}`,
        'Claim history:',
        ...claim.history.map(entry =>
          `${this.formatDate(entry.changedAt)} — ${
            this.statusLabel(entry.status)
          }`
        )
      ];

      if (claim.requiresInformation) {

        messages.push(
          'Additional information is required for your claim.'
        );
      }

      return {
        messages,
        quickReplies: [MY_CLAIMS, BACK]
      };

    } catch (error) {

      if (error instanceof HttpErrorResponse) {

        if (error.status === 401) {
          return this.signIn();
        }

        if (error.status === 404) {

          this.choices.clear();

          return {
            messages: ['This claim is no longer available.'],
            quickReplies: [MY_CLAIMS, BACK]
          };
        }
      }

      throw error;
    }
  }

  private signIn(): ChatReply {

    this.session.signOut();
    this.choices.clear();

    this.afterSignIn.set(this.id);

    return {
      messages: ['Please sign in to view your claims.'],
      next: 'sign-in'
    };
  }

  private statusLabel(status: string): string {

    const labels: Record<string, string> = {
      Received: 'Received',
      SupervisorReview: 'Supervisor Review',
      DepartmentalProcessing: 'Departmental Processing',
      AwaitingInformation: 'Awaiting Information',
      Resolved: 'Resolved',
      Closed: 'Closed'
    };

    return labels[status] ?? status;
  }

  private formatDate(value: string): string {

    return new Intl.DateTimeFormat('en-GB', {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone: 'Asia/Muscat'
    }).format(new Date(value));
  }
}