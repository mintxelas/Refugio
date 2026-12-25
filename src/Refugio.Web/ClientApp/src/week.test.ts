import { describe, expect, it } from 'vitest';
import { addDays, isOnDay, startOfWeek, weekDays, weekRange } from './week';
import { localDate } from './dates';

describe('week', () => {
  it('starts on the Monday before a Sunday', () => {
    expect(localDate(startOfWeek(new Date(2026, 11, 13, 18)))).toBe('2026-12-07');
  });

  it('starts on the same day for a Monday, at midnight', () => {
    const monday = startOfWeek(new Date(2026, 11, 7, 15, 30));
    expect(localDate(monday)).toBe('2026-12-07');
    expect(monday.getHours()).toBe(0);
  });

  it('spans seven days across a month end', () => {
    const days = weekDays(new Date(2026, 11, 28)).map(localDate);
    expect(days).toEqual(['2026-12-28', '2026-12-29', '2026-12-30', '2026-12-31', '2027-01-01', '2027-01-02', '2027-01-03']);
  });

  it('asks for the week as local from/to', () => {
    expect(weekRange(new Date(2026, 11, 7))).toEqual({ from: '2026-12-07T00:00:00', to: '2026-12-14T00:00:00' });
  });

  it('places a stored time on its local day', () => {
    expect(isOnDay('2026-12-08T09:30:00', new Date(2026, 11, 8))).toBe(true);
    expect(isOnDay('2026-12-08T09:30:00', addDays(new Date(2026, 11, 8), 1))).toBe(false);
  });
});
