import { formatDate, formatDay, resolveIncidentDate, todayInMuscat } from './incident-date';

describe('incident dates', () => {
  it("uses Muscat's date, not UTC's", () => {
    // 21:30 UTC on 20 Dec is already 01:30 on 21 Dec in Muscat (UTC+4).
    expect(todayInMuscat(new Date('2026-12-20T21:30:00Z'))).toBe('2026-12-21');
  });

  it('understands today and yesterday, in English and Arabic', () => {
    expect(resolveIncidentDate('Today', '2026-12-21')).toBe('2026-12-21');
    expect(resolveIncidentDate('yesterday', '2026-12-21')).toBe('2026-12-20');
    expect(resolveIncidentDate('أمس', '2026-01-01')).toBe('2025-12-31');
  });

  it('reads written dates, day first', () => {
    expect(resolveIncidentDate('20/12/2026', '2026-12-21')).toBe('2026-12-20');
    expect(resolveIncidentDate('5-1-2026', '2026-12-21')).toBe('2026-01-05');
    expect(resolveIncidentDate('2026-12-20', '2026-12-21')).toBe('2026-12-20');
  });

  it('never guesses: anything else, or a date that does not exist, is null', () => {
    expect(resolveIncidentDate('last week', '2026-12-21')).toBeNull();
    expect(resolveIncidentDate('31/02/2026', '2026-12-21')).toBeNull();
  });

  it('writes the date out for the confirmation question', () => {
    expect(formatDate('2026-12-20')).toBe('Sunday, 20 December 2026');
  });

  it('shows when a draft was last changed as the day in Muscat', () => {
    // 21:30 UTC on the 20th is already 01:30 on the 21st in Muscat.
    expect(formatDay('2026-12-20T21:30:00Z')).toBe('Mon 21 Dec');
  });
});
