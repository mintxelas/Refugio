import { localDateTimeSeconds } from './dates';

/** The Monday, at midnight, of the week holding d: the calendar's weeks start on Monday. */
export function startOfWeek(d: Date): Date {
  const day = d.getDay(); // 0=Sun
  const monday = new Date(d);
  monday.setDate(d.getDate() - day + (day === 0 ? -6 : 1));
  monday.setHours(0, 0, 0, 0);
  return monday;
}

export function addDays(d: Date, n: number): Date {
  const r = new Date(d);
  r.setDate(r.getDate() + n);
  return r;
}

/** The seven days from weekStart. */
export const weekDays = (weekStart: Date) => Array.from({ length: 7 }, (_, i) => addDays(weekStart, i));

/** The events API's from/to for the week, in local wall-clock time as events are stored. */
export const weekRange = (weekStart: Date) => ({
  from: localDateTimeSeconds(weekStart),
  to: localDateTimeSeconds(addDays(weekStart, 7)),
});

/** Whether a stored event time falls on the given local day. */
export const isOnDay = (dateTime: string, day: Date) => new Date(dateTime).toDateString() === day.toDateString();
