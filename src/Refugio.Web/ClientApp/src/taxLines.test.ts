import { describe, it, expect } from 'vitest';
import { expectedImporte, taxLinesTotal } from './taxLines';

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

describe('taxLinesTotal', () => {
  it('adds base and importe over all lines in whole cents', () => {
    expect(taxLinesTotal([{ base: 100, importe: 21 }, { base: 0.1, importe: 0.2 }])).toBe(121.3);
  });
});
