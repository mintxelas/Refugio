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
