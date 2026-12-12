import { describe, expect, it } from 'vitest';
import { formatEuro } from './format';

describe('formatEuro', () => {
  it('uses Spanish separators and the euro sign', () => {
    expect(formatEuro(1234.5).replace(/\s/g, ' ')).toBe('1234,50 €');
  });
});
