// BR-INC-02: dates are resolved in Asia/Muscat against today's date, then the customer
// confirms them. Only simple answers are understood here; the AI reads freer text later.

// Today's date in Muscat as YYYY-MM-DD, whatever time zone the browser is in.
export function todayInMuscat(now: Date): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Muscat',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(now);
}

// "today", "yesterday" (English or Arabic) or a written date -> YYYY-MM-DD.
// Null when the text isn't a date we understand: the step then asks again, it never guesses.
export function resolveIncidentDate(text: string, today: string): string | null {
  const answer = text.trim().toLowerCase();
  if (['today', 'اليوم'].includes(answer)) {
    return today;
  }
  if (['yesterday', 'أمس', 'امس'].includes(answer)) {
    return addDays(today, -1);
  }

  const isoDate = answer.match(/^(\d{4})-(\d{1,2})-(\d{1,2})$/);
  if (isoDate) {
    return realDate(+isoDate[1], +isoDate[2], +isoDate[3]);
  }

  // Day first (20/12/2026), the way dates are written in Oman.
  const dayFirst = answer.match(/^(\d{1,2})[/.-](\d{1,2})[/.-](\d{4})$/);
  if (dayFirst) {
    return realDate(+dayFirst[3], +dayFirst[2], +dayFirst[1]);
  }
  return null;
}

// For the confirmation question: "Sunday, 20 December 2026".
export function formatDate(isoDate: string): string {
  return new Intl.DateTimeFormat('en-GB', {
    timeZone: 'UTC',
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(new Date(`${isoDate}T00:00:00Z`));
}

// For the "Continue my report" list: a moment in time -> "Mon 21 Dec", as the day in Muscat.
export function formatDay(timestamp: string): string {
  const parts = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Asia/Muscat',
    weekday: 'short',
    day: 'numeric',
    month: 'short',
  }).formatToParts(new Date(timestamp));
  const part = (type: string) => parts.find((p) => p.type === type)?.value;
  return `${part('weekday')} ${part('day')} ${part('month')}`;
}

// Null for dates that don't exist, such as 31/02/2026.
function realDate(year: number, month: number, day: number): string | null {
  const date = new Date(Date.UTC(year, month - 1, day));
  const exists =
    date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
  return exists ? date.toISOString().slice(0, 10) : null;
}

function addDays(isoDate: string, days: number): string {
  const date = new Date(`${isoDate}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}
