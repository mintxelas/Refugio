/**
 * IVA amount for a tax line, rounded half-up to the cent like the server
 * (MidpointRounding.AwayFromZero). Works in integer cents and hundredths of a percent,
 * so binary floats cannot move a half-cent case to the wrong side.
 */
export function expectedImporte(ivaPercent: number, base: number): number {
  const rateHundredths = Math.round(ivaPercent * 100);
  const baseCents = Math.round(base * 100);
  const product = rateHundredths * baseCents; // importe in units of 1/10000 cent
  const cents = Math.sign(product) * Math.floor((Math.abs(product) + 5000) / 10000);
  return cents / 100;
}

/** Invoice total of the lines (base plus IVA), summed in whole cents so floats cannot drift. */
export function taxLinesTotal(lines: { base: number; importe: number }[]): number {
  const cents = lines.reduce((sum, l) => sum + Math.round(l.base * 100) + Math.round(l.importe * 100), 0);
  return cents / 100;
}
