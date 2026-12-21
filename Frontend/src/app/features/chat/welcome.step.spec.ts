import { WelcomeStep } from './welcome.step';

describe('WelcomeStep', () => {
  const step = new WelcomeStep();

  it('says what it can do and offers three ways to start', async () => {
    const reply = await step.start();

    expect(reply.messages[0]).toContain('report damage to your car');
    expect(reply.quickReplies).toEqual([
      'Report an incident',
      'Continue my report',
      'Ask about my policy',
    ]);
  });

  it('accepts a typed choice in any letter case', async () => {
    const reply = await step.handle('report an INCIDENT');

    expect(reply.messages[0]).toContain('check who you are');
  });

  it('asks to choose an option when the text is something else', async () => {
    const reply = await step.handle('my car was hit');

    expect(reply.messages[0]).toContain('choose one of the options');
    expect(reply.quickReplies).toHaveLength(3);
  });
});
