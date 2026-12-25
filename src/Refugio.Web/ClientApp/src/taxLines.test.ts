import { describe, it, expect } from 'vitest';
import { expectedIvaAmount, taxLineError, taxLinesTotal } from './taxLines';

describe('expectedIvaAmount (half-up, like the server)', () => {
  it('rounds half a cent up', () => {
    expect(expectedIvaAmount(21, 0.50)).toBe(0.11);
    expect(expectedIvaAmount(10, 0.35)).toBe(0.04);
  });

  it('keeps exact results and rounds below half down', () => {
    expect(expectedIvaAmount(21, 100)).toBe(21);
    expect(expectedIvaAmount(10, 190.91)).toBe(19.09);
  });

  it('handles fractional rates', () => {
    expect(expectedIvaAmount(5.5, 10.10)).toBe(0.56);
  });
});

describe('taxLinesTotal', () => {
  it('adds tax base and IVA amount over all lines in whole cents', () => {
    expect(taxLinesTotal([{ taxBase: 100, ivaAmount: 21 }, { taxBase: 0.1, ivaAmount: 0.2 }])).toBe(121.3);
  });
});

describe('taxLineError (the form row as typed)', () => {
  it('accepts a line whose IVA amount is the rate of the base', () => {
    expect(taxLineError({ ivaRate: '21', taxBase: '100', ivaAmount: '21' })).toBeNull();
  });

  it('wants every field', () => {
    expect(taxLineError({ ivaRate: '21', taxBase: '', ivaAmount: '21' })).toBe('Todos los campos son obligatorios.');
  });

  it('wants a base over 0', () => {
    expect(taxLineError({ ivaRate: '21', taxBase: '0', ivaAmount: '0' })).toBe('La base debe ser mayor que 0.');
  });

  it('names the IVA amount the line should have', () => {
    expect(taxLineError({ ivaRate: '21', taxBase: '100', ivaAmount: '20' })).toBe('El importe debe ser 21% × Base = 21.00.');
  });
});
