import { TestBed } from '@angular/core/testing';
import { CustomerSession } from '../../core/customer-session';
import { AfterSignIn } from '../identity/after-sign-in';
import { WelcomeStep } from './welcome.step';

describe('WelcomeStep', () => {
  let step: WelcomeStep;

  beforeEach(() => {
    step = TestBed.runInInjectionContext(() => new WelcomeStep());
  });

  it('says what it can do and offers three ways to start', async () => {
    const reply = await step.start();

    expect(reply.messages[0]).toContain('report damage to your car');
    expect(reply.quickReplies).toEqual([
      'Report an incident',
      'Continue my report',
      'Ask about my policy',
      'Track my claims'
    ]);
  });

  it('accepts a typed choice in any letter case and signs the customer in first', async () => {
    const reply = await step.handle('report an INCIDENT');

    expect(reply.next).toBe('sign-in');
    expect(TestBed.inject(AfterSignIn).take()).toBe('incident');
  });

  it('remembers where to go after sign-in', async () => {
    await step.handle('Ask about my policy');

    expect(TestBed.inject(AfterSignIn).take()).toBe('policies');
  });

  it('asks to choose an option when the text is something else', async () => {
    const reply = await step.handle('my car was hit');

    expect(reply.messages[0]).toContain('choose one of the options');
    expect(reply.quickReplies).toHaveLength(4);
  });

  it('hands a signed-in customer over to the incident step', async () => {
    TestBed.inject(CustomerSession).signIn('token');

    const reply = await step.handle('Report an incident');

    expect(reply.next).toBe('incident');
  });

  it('hands a signed-in customer over to their open reports', async () => {
    TestBed.inject(CustomerSession).signIn('token');

    const reply = await step.handle('Continue my report');

    expect(reply.next).toBe('resume');
  });
});
