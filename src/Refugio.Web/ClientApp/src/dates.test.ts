import { beforeAll, describe, expect, it, vi } from 'vitest';
import { localDate, localDateTime, localDateTimeSeconds } from './dates';

describe('local dates', () => {
  beforeAll(() => {
    vi.stubEnv('TZ', 'Europe/Madrid');
  });

  it('keeps the local day just after midnight', () => {
    const d = new Date(2026, 11, 7, 0, 30);
    expect(localDate(d)).toBe('2026-12-07');
    expect(localDateTime(d)).toBe('2026-12-07T00:30');
  });

  it('month range starts at local midnight of day 1', () => {
    expect(localDateTimeSeconds(new Date(2026, 11, 1))).toBe('2026-12-01T00:00:00');
  });
});
