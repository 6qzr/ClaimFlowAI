import { HttpErrorResponse } from '@angular/common/http';
import { CustomerSession } from '../../core/customer-session';
import { AfterSignIn } from './after-sign-in';
import { Challenge, IdentityApi, SignedIn, StartRequest } from './identity-api';
import { normalizeMobile, OPTION_A, OPTION_B, SignInStep } from './sign-in.step';

// Answers like the API: Ahmed's details and code 123456 work; everything else is a 400.
class FakeApi {
  requests: StartRequest[] = [];
  confirmCalls = 0;
  startStatus = 200;
  down = false;

  async start(request: StartRequest): Promise<Challenge> {
    if (this.down) throw new Error('API down');
    this.requests.push(request);
    if (this.startStatus !== 200) throw new HttpErrorResponse({ status: this.startStatus });
    const known =
      (request.mobile === '+96891000001' && request.licenceNumber === 'LIC-1001') ||
      request.policyNumber === 'AMN-POL-0004';
    if (!known) throw new HttpErrorResponse({ status: 400 });
    return { challengeId: 'c1', maskedMobile: '****0001', expiresAt: '' };
  }

  async confirm(challengeId: string, code: string): Promise<SignedIn> {
    this.confirmCalls++;
    if (challengeId !== 'c1' || code !== '123456') throw new HttpErrorResponse({ status: 400 });
    return { token: 't1', role: 'customer-full', expiresAt: '' };
  }

  async policies() {
    return [];
  }
}

describe('SignInStep', () => {
  let api: FakeApi;
  let session: CustomerSession;
  let afterSignIn: AfterSignIn;
  let step: SignInStep;

  beforeEach(() => {
    api = new FakeApi();
    session = new CustomerSession();
    afterSignIn = new AfterSignIn();
    step = new SignInStep(api as unknown as IdentityApi, session, afterSignIn);
  });

  async function optionA(mobile = '9100 0001', licence = 'lic-1001') {
    await step.start();
    await step.handle(OPTION_A);
    await step.handle(mobile);
    return step.handle(licence);
  }

  it('offers both ways to sign in', async () => {
    const reply = await step.start();

    expect(reply.quickReplies).toEqual([OPTION_A, OPTION_B]);
  });

  it('Option A asks for the mobile, then the licence, then sends a code', async () => {
    const reply = await optionA();

    expect(api.requests[0]).toEqual({
      method: 'A',
      mobile: '+96891000001',
      licenceNumber: 'LIC-1001',
    });
    expect(reply.messages[0]).toContain('****0001');
  });

  it('Option B asks only for the policy number', async () => {
    await step.start();
    await step.handle(OPTION_B);
    await step.handle('amn-pol-0004');

    expect(api.requests[0]).toEqual({ method: 'B', policyNumber: 'AMN-POL-0004' });
  });

  it('the right code signs the customer in and goes where they were going', async () => {
    afterSignIn.set('resume');
    await optionA();

    const reply = await step.handle('123456');

    expect(session.token()).toBe('t1');
    expect(reply.next).toBe('resume');
  });

  it('a retry after sign-in goes on without sending the used code again', async () => {
    afterSignIn.set('incident');
    await optionA();
    await step.handle('123456');

    // The shell's "Try again" sends the same text when the next step failed to start.
    const retry = await step.handle('123456');

    expect(retry.next).toBe('incident');
    expect(api.confirmCalls).toBe(1);
  });

  it('accepts a code typed with spaces', async () => {
    await optionA();

    const reply = await step.handle('123 456');

    expect(session.token()).toBe('t1');
    expect(reply.next).toBeDefined();
  });

  it('wrong details get the generic message and start again', async () => {
    const reply = await optionA('91000001', 'LIC-9999');

    expect(reply.messages[0]).toBe("We couldn't verify those details. Check them and try again.");
    expect(reply.quickReplies).toEqual([OPTION_A, OPTION_B]);
  });

  it('a wrong code offers a new code, and nobody is signed in', async () => {
    await optionA();

    const reply = await step.handle('000000');

    expect(session.isSignedIn()).toBe(false);
    expect(reply.quickReplies).toContain('Send a new code');
  });

  it('a lockout says to try again in 15 minutes', async () => {
    api.startStatus = 429;

    const reply = await optionA();

    expect(reply.messages[0]).toContain('15 minutes');
  });

  it('lets the chat show "Try again" when the API is down', async () => {
    api.down = true;

    await expect(optionA()).rejects.toThrow('API down');
  });

  it('reads Omani mobile numbers in the usual formats', () => {
    expect(normalizeMobile('9100 0001')).toBe('+96891000001');
    expect(normalizeMobile('968 9100 0001')).toBe('+96891000001');
    expect(normalizeMobile('+968 9100-0001')).toBe('+96891000001');
  });
});
