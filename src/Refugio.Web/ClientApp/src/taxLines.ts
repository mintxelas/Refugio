/**
 * IVA amount for a tax line, rounded half-up to the cent like the server
 * (MidpointRounding.AwayFromZero). Works in integer cents and hundredths of a percent,
 * so binary floats cannot move a half-cent case to the wrong side.
 */
export function expectedIvaAmount(ivaRate: number, taxBase: number): number {
  const rateHundredths = Math.round(ivaRate * 100);
  const baseCents = Math.round(taxBase * 100);
  const product = rateHundredths * baseCents; // IVA amount in units of 1/10000 cent
  const cents = Math.sign(product) * Math.floor((Math.abs(product) + 5000) / 10000);
  return cents / 100;
}

/** Invoice total of the lines (base plus IVA), summed in whole cents so floats cannot drift. */
export function taxLinesTotal(lines: { taxBase: number; ivaAmount: number }[]): number {
  const cents = lines.reduce((sum, l) => sum + Math.round(l.taxBase * 100) + Math.round(l.ivaAmount * 100), 0);
  return cents / 100;
}

/** A tax line as the form holds it: the three amounts as typed. */
export type TaxLineInput = { ivaRate: string; taxBase: string; ivaAmount: string };

/** What is wrong with a typed tax line, or null when it is a valid line. */
export function taxLineError(row: TaxLineInput): string | null {
  const iva = parseFloat(row.ivaRate);
  const taxBase = parseFloat(row.taxBase);
  const ivaAmount = parseFloat(row.ivaAmount);
  if (isNaN(iva) || isNaN(taxBase) || isNaN(ivaAmount)) return 'Todos los campos son obligatorios.';
  if (taxBase <= 0) return 'La base debe ser mayor que 0.';
  const expected = expectedIvaAmount(iva, taxBase);
  if (expected !== ivaAmount) return `El importe debe ser ${iva}% × Base = ${expected.toFixed(2)}.`;
  return null;
}
