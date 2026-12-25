import { expect, test, type Page } from '@playwright/test';
import { cspViolations } from './csp';
import { logIn } from './session';

// A 1x1 PNG: the server checks the magic bytes, not the size.
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==', 'base64');

async function openFunds(page: Page) {
  await logIn(page);
  await page.getByRole('tab', { name: 'Fondos' }).click();
  await expect(page.getByRole('tab', { name: 'Donaciones' })).toBeVisible();
}

test('add a donation, then edit it with a decimal comma', async ({ page }) => {
  const violations = cspViolations(page);
  const donor = `Luis ${Date.now()}`;
  await openFunds(page);

  await page.getByRole('button', { name: 'Añadir' }).click();
  await page.getByLabel('Nombre del donante').fill(donor);
  await page.getByLabel('Importe').fill('20');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page).toHaveURL(/\/m\/funds\?tab=donations$/);

  await page.getByRole('link', { name: donor }).click();
  // Fondos stays mounted, hidden, under the edit: getByRole skips its fields, getByLabel would not.
  await page.getByRole('textbox', { name: 'Importe' }).fill('25,5');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page.getByRole('link', { name: donor }).locator('xpath=..')).toContainText('25,50');
  expect(violations).toEqual([]);
});

test('add an expense with a tax line and attach a receipt', async ({ page }) => {
  const violations = cspViolations(page);
  const description = `Pienso ${Date.now()}`;
  await openFunds(page);
  await page.getByRole('tab', { name: 'Gastos' }).click();

  await page.getByRole('button', { name: 'Añadir' }).click();
  await page.getByLabel('Descripción').fill(description);
  await page.getByLabel('Importe', { exact: true }).fill('121');
  await page.getByLabel('IVA % línea 1').fill('21');
  await page.getByLabel('Base línea 1').fill('100');
  await page.getByLabel('Importe IVA línea 1').fill('21');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page).toHaveURL(/\/m\/funds\?tab=expenses$/);

  await page.getByRole('link', { name: description }).click();
  await expect(page.getByRole('button', { name: 'Hacer foto' })).toBeVisible();
  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Elegir de la galería' }).click();
  await (await chooser).setFiles({ name: 'ticket.png', mimeType: 'image/png', buffer: png });
  await expect(page.getByRole('img', { name: 'Justificante' })).toBeVisible();
  expect(violations).toEqual([]);
});

test('add a goal and see its progress; the summary loads', async ({ page }) => {
  const title = `Furgoneta ${Date.now()}`;
  await openFunds(page);
  await page.getByRole('tab', { name: 'Objetivos' }).click();

  await page.getByRole('button', { name: 'Añadir objetivo' }).click();
  await page.getByLabel('Título').fill(title);
  await page.getByLabel('Importe objetivo').fill('1000');
  await page.getByLabel('Importe actual').fill('250');
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page.getByRole('link', { name: title }).locator('xpath=..')).toContainText('25% de');

  await page.getByRole('tab', { name: 'Resumen' }).click();
  await expect(page.getByText('Total ingresos')).toBeVisible();
});

test('the donations and expenses CSV downloads answer with a CSV', async ({ page }) => {
  await openFunds(page);
  for (const [segment, path] of [['Donaciones', '/api/export/donations'], ['Gastos', '/api/export/expenses']]) {
    await page.getByRole('tab', { name: segment }).click();
    const answer = page.context().waitForEvent('response', r => r.url().endsWith(path));
    await page.getByRole('button', { name: 'Descargar CSV' }).click();
    const response = await answer;
    expect(response.status()).toBe(200);
    expect(response.headers()['content-type']).toContain('text/csv');
  }
});

test('the header buttons fit on the phone screen in every segment', async ({ page }) => {
  await openFunds(page);
  const width = page.viewportSize()!.width;
  for (const [segment, button] of [['Donaciones', 'Añadir'], ['Objetivos', 'Añadir objetivo']]) {
    await page.getByRole('tab', { name: segment }).click();
    const box = await page.getByRole('button', { name: button, exact: true }).boundingBox();
    expect(box!.x + box!.width).toBeLessThanOrEqual(width - 16);
  }
});
