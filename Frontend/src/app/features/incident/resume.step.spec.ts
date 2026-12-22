import { DraftToResume } from './draft-to-resume';
import { DraftSummary, IncidentApi } from './incident-api';
import { ResumeStep } from './resume.step';

describe('ResumeStep', () => {
  let drafts: DraftSummary[];
  let toResume: DraftToResume;
  let step: ResumeStep;

  beforeEach(() => {
    drafts = [];
    toResume = new DraftToResume();
    const api = { listDrafts: async () => drafts } as unknown as IncidentApi;
    step = new ResumeStep(api, toResume);
  });

  it('offers a new report when there is nothing to continue', async () => {
    const reply = await step.start();

    expect(reply.messages[0]).toBe("You don't have a report in progress.");
    expect(reply.quickReplies).toEqual(['Start a new report']);
  });

  it('lists each open draft by day and what happened', async () => {
    drafts = [
      { id: 'd2', lastActivityAt: '2026-12-21T06:00:00Z', description: 'Someone reversed into my car at the mall car park' },
      { id: 'd1', lastActivityAt: '2026-12-19T06:00:00Z', description: null },
    ];

    const reply = await step.start();

    expect(reply.messages[0]).toContain('2 reports in progress');
    expect(reply.quickReplies).toEqual([
      'Mon 21 Dec: Someone reversed into my car at the mall…',
      'Sat 19 Dec: No details yet',
      'Start a new report',
    ]);
  });

  it('numbers drafts that would look the same', async () => {
    drafts = [
      { id: 'd2', lastActivityAt: '2026-12-21T06:00:00Z', description: null },
      { id: 'd1', lastActivityAt: '2026-12-21T05:00:00Z', description: null },
    ];

    const reply = await step.start();

    expect(reply.quickReplies?.slice(0, 2)).toEqual(['Mon 21 Dec: No details yet', 'Mon 21 Dec: No details yet (2)']);
  });

  it('hands the chosen draft to the incident step', async () => {
    drafts = [{ id: 'd1', lastActivityAt: '2026-12-21T06:00:00Z', description: 'A car hit mine' }];
    await step.start();

    const reply = await step.handle('Mon 21 Dec: A car hit mine');

    expect(reply.next).toBe('incident');
    expect(toResume.take()).toBe('d1');
  });

  it('starts a new report when asked', async () => {
    toResume.choose('d1');
    await step.start();

    const reply = await step.handle('Start a new report');

    expect(reply.next).toBe('incident');
    expect(toResume.take()).toBeNull();
  });

  it('asks again when the text matches no report', async () => {
    drafts = [{ id: 'd1', lastActivityAt: '2026-12-21T06:00:00Z', description: 'A car hit mine' }];
    await step.start();

    const reply = await step.handle('the blue one');

    expect(reply.messages[0]).toContain('choose one of the reports');
    expect(reply.next).toBeUndefined();
  });
});
