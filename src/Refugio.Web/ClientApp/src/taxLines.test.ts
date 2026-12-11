import { describe, it, expect } from 'vitest';
import { expectedImporte } from './taxLines';

describe('expectedImporte (half-up, like the server)', () => {
  it('rounds half a cent up', () => {
    expect(expectedImporte(21, 0.50)).toBe(0.11);
    expect(expectedImporte(10, 0.35)).toBe(0.04);
  });

  it('keeps exact results and rounds below half down', () => {
    expect(expectedImporte(21, 100)).toBe(21);
    expect(expectedImporte(10, 190.91)).toBe(19.09);
  });

  it('handles fractional rates', () => {
    expect(expectedImporte(5.5, 10.10)).toBe(0.56);
  });
});
