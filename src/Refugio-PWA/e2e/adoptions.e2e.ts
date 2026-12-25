import { expect, test, type Page } from '@playwright/test';
import { cspViolations } from './csp';
import { logIn } from './session';

/** A fresh Available dog through the API, so the test does not depend on the seed's statuses. */
async function checkInDog(page: Page, name: string) {
  // The API wants the antiforgery token on writes, as the SPA client sends it.
  const token = await (await page.request.get('/api/antiforgery/token')).text();
  const response = await page.request.post('/api/dogs', {
    headers: { 'X-XSRF-TOKEN': token },
    data: { name, breed: 'Galgo', ageMonths: 14, gender: 'Female', weightKg: 20, traits: null, notes: null, arrivalDate: '2026-12-01' },
  });
  expect(response.ok()).toBe(true);
}

async function openAdoptions(page: Page) {
  await logIn(page);
  await expect(page.getByRole('tab', { name: 'Adopciones' })).toBeVisible();
}

/** The card that holds this applicant's link: the innermost block with both the link and the action. */
const card = (page: Page, applicant: string, action: string) => page.locator('div')
  .filter({ has: page.getByRole('link', { name: applicant }) })
  .filter({ has: page.getByRole('button', { name: action }) })
  .last();

async function apply(page: Page, dog: string, applicant: string) {
  await page.getByRole('tab', { name: 'Adopciones' }).click();
  await page.getByRole('button', { name: 'Nueva solicitud' }).click();
  await page.getByRole('button', { name: 'Perro' }).click();
  await page.getByRole('button', { name: dog }).click();
  await page.getByLabel('Nombre del solicitante').fill(applicant);
  await page.getByRole('button', { name: 'Enviar' }).click();
  await expect(page).toHaveURL(/\/m\/adoptions$/);
}

test('apply, advance, edit and reject an adoption', async ({ page }) => {
  const violations = cspViolations(page);
  const stamp = Date.now();
  const dog = `Kira ${stamp}`;
  const applicant = `Ana ${stamp}`;
  await openAdoptions(page);
  await checkInDog(page, dog);

  await apply(page, dog, applicant);
  await expect(page.getByRole('link', { name: applicant })).toBeVisible();

  await card(page, applicant, 'Avanzar').getByRole('button', { name: 'Avanzar' }).click();
  await expect(page.getByRole('link', { name: applicant })).toBeHidden();
  await page.getByRole('radio', { name: /^Entrevista/ }).click();
  await page.getByRole('link', { name: applicant }).click();

  await expect(page.getByRole('radio', { name: 'Entrevista', exact: true })).toBeChecked();
  await page.getByRole('switch', { name: 'Cuota pre-adopción cobrada' }).click();
  await page.getByRole('button', { name: 'Forma de pago pre-adopción' }).click();
  await page.getByRole('button', { name: 'Bizum' }).click();
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page).toHaveURL(/\/m\/adoptions$/);

  page.once('dialog', dialog => dialog.accept());
  await card(page, applicant, 'Rechazar').getByRole('button', { name: 'Rechazar' }).click();
  await page.getByRole('radio', { name: /^Rechazada/ }).click();
  await expect(page.getByRole('link', { name: applicant })).toBeVisible();
  expect(violations).toEqual([]);
});

test('CSV opens the adoptions export', async ({ page }) => {
  await openAdoptions(page);
  await page.getByRole('tab', { name: 'Adopciones' }).click();

  // The download opens in a new window whose URL stays blank: watch the export's answer instead.
  const answer = page.context().waitForEvent('response', r => r.url().endsWith('/api/export/adoptions'));
  await page.getByRole('button', { name: 'Descargar CSV' }).click();

  const response = await answer;
  expect(response.status()).toBe(200);
  expect(response.headers()['content-type']).toContain('text/csv');
});

test('the header buttons fit on the phone screen', async ({ page }) => {
  await openAdoptions(page);
  await page.getByRole('tab', { name: 'Adopciones' }).click();

  const button = await page.getByRole('button', { name: 'Nueva solicitud' }).boundingBox();
  const width = page.viewportSize()!.width;
  expect(button!.x + button!.width).toBeLessThanOrEqual(width - 16);
});
