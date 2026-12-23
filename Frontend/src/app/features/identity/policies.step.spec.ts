import { IdentityApi, PolicySummary } from './identity-api';
import { PoliciesStep } from './policies.step';

describe('PoliciesStep', () => {
  function stepWith(policies: PolicySummary[]) {
    const api = { policies: async () => policies } as unknown as IdentityApi;
    return new PoliciesStep(api);
  }

  it('lists the policies the session may see', async () => {
    const reply = await stepWith([
      { id: 'p1', policyNumber: 'AMN-POL-0001', productCode: 'comprehensive', status: 'active' },
      { id: 'p5', policyNumber: 'AMN-POL-0005', productCode: 'basic', status: 'lapsed' },
    ]).start();

    expect(reply.messages).toContain('AMN-POL-0001: Comprehensive, active');
    expect(reply.messages).toContain('AMN-POL-0005: Basic, lapsed');
  });

  it('explains what to do when there is no policy (BR-ID-07)', async () => {
    const reply = await stepWith([]).start();

    expect(reply.messages[0]).toContain('sign in with its policy number');
  });

  it('goes on to report an incident', async () => {
    const reply = await stepWith([]).handle('Report an incident');

    expect(reply.next).toBe('incident');
  });
});
