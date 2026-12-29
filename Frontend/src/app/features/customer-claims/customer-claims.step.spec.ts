import { HttpErrorResponse } from '@angular/common/http';

import {
  CustomerClaimsApi,
  CustomerClaimDetails,
  CustomerClaimSummary
} from './customer-claims-api';

import { CustomerClaimsStep } from './customer-claims.step';
import { CustomerSession } from '../../core/customer-session';
import { AfterSignIn } from '../identity/after-sign-in';

describe('CustomerClaimsStep', () => {

  let step: CustomerClaimsStep;
  let session: CustomerSession;
  let afterSignIn: AfterSignIn;
  let claims: CustomerClaimSummary[];
  let details: CustomerClaimDetails;
  let requestedReference: string;

  beforeEach(() => {

    session = new CustomerSession();
    session.signIn('test-token');

    afterSignIn = new AfterSignIn();

    requestedReference = '';

    claims = [
      {
        reference: 'AMN-2026-000001',
        status: 'DepartmentalProcessing',
        submittedAt: '2026-12-29T08:00:00Z',
        requiresInformation: false
      }
    ];

    details = {
      ...claims[0],
      history: [
        {
          status: 'Received',
          changedAt: '2026-12-29T08:00:00Z'
        },
        {
          status: 'SupervisorReview',
          changedAt: '2026-12-29T09:00:00Z'
        },
        {
          status: 'DepartmentalProcessing',
          changedAt: '2026-12-29T10:00:00Z'
        }
      ]
    };

    const api = {
      listClaims: async () => claims,

      getClaim: async (reference: string) => {

        requestedReference = reference;

        return details;
      }
    } as unknown as CustomerClaimsApi;

    step = new CustomerClaimsStep(
      api,
      session,
      afterSignIn
    );
  });

  it('lists submitted claims', async () => {

    const reply = await step.start();

    expect(reply.quickReplies).toContain(
      'AMN-2026-000001 — Departmental Processing'
    );
  });

  it('shows an empty state when there are no claims', async () => {

    claims = [];

    const reply = await step.start();

    expect(reply.messages[0]).toContain(
      'do not have any submitted claims'
    );
  });

  it('shows the selected claim status and history', async () => {

    await step.start();

    const reply = await step.handle(
      'AMN-2026-000001 — Departmental Processing'
    );

    expect(reply.messages).toContain(
      'Current status: Departmental Processing'
    );

    expect(reply.messages).toContain('Claim history:');

    expect(reply.messages.some(
      message => message.includes('Supervisor Review')
    )).toBe(true);

    expect(requestedReference).toBe('AMN-2026-000001');
  });

  it('shows when additional information is required', async () => {

    details.requiresInformation = true;

    await step.start();

    const reply = await step.handle(
      'AMN-2026-000001 — Departmental Processing'
    );

    expect(reply.messages).toContain(
      'Additional information is required for your claim.'
    );
  });

  it('does not request an unlisted claim', async () => {

    await step.start();

    const reply = await step.handle('AMN-2026-999999');

    expect(reply.messages[0]).toContain(
      'Please select one of your claims'
    );

    expect(requestedReference).toBe('');
  });

  it('returns to the welcome menu', async () => {

    const reply = await step.handle('Back to main menu');

    expect(reply.next).toBe('welcome');
  });

  it('requires sign-in before viewing claims', async () => {

    session.signOut();

    const reply = await step.start();

    expect(reply.next).toBe('sign-in');
    expect(afterSignIn.take()).toBe('customer-claims');
  });

  it('handles an expired session', async () => {

    const api = {
      listClaims: async () => {
        throw new HttpErrorResponse({ status: 401 });
      }
    } as unknown as CustomerClaimsApi;

    step = new CustomerClaimsStep(
      api,
      session,
      afterSignIn
    );

    const reply = await step.start();

    expect(reply.next).toBe('sign-in');
    expect(session.isSignedIn()).toBe(false);
    expect(afterSignIn.take()).toBe('customer-claims');
  });
});