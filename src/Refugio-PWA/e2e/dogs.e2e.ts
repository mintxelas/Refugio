import { expect, test, type Page } from '@playwright/test';
import { logIn } from './session';

// A 1x1 PNG: the server checks the magic bytes, not the size.
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==', 'base64');

function cspViolations(page: Page) {
  const violations: string[] = [];
  page.on('console', m => { if (/Content Security Policy|Refused to/i.test(m.text())) violations.push(m.text()); });
  return violations;
}

async function openDogs(page: Page) {
  await logIn(page);
  await page.getByRole('tab', { name: 'Perros' }).click();
  await expect(page.getByText('Cooper')).toBeVisible();
}

test('the list filters by status and finds by name', async ({ page }) => {
  const violations = cspViolations(page);
  await openDogs(page);

  await page.getByRole('radio', { name: 'Adoptado' }).click();
  await expect(page.getByRole('radio', { name: 'Adoptado' })).toBeChecked();
  await page.getByRole('radio', { name: 'Todos' }).click();
  await page.getByLabel('Buscar perros').fill('Rocky');
  await page.getByLabel('Buscar perros').press('Enter');

  await expect(page.getByText('Rocky')).toBeVisible();
  await expect(page.getByText('Cooper')).toBeHidden();
  expect(violations).toEqual([]);
});

test('check in, edit with a decimal comma and add a gallery photo', async ({ page }) => {
  const violations = cspViolations(page);
  const name = `Nala ${Date.now()}`;
  await openDogs(page);

  await page.getByRole('button', { name: 'Registrar Perro' }).click();
  await page.getByLabel('Nombre').fill(name);
  await page.getByLabel('Raza').fill('Galgo');
  await page.getByLabel('Edad (meses)').fill('14');
  await page.getByLabel('Peso (kg)').fill('20');
  await expect(page.getByLabel('Fecha de entrada')).toHaveAttribute('type', 'date');
  await page.getByRole('button', { name: 'Registrar', exact: true }).click();
  await expect(page).toHaveURL(/\/m\/dogs\/\d+$/);
  await expect(page.getByRole('heading', { name })).toBeVisible();

  await page.getByRole('button', { name: 'Editar' }).click();
  await page.getByLabel('Peso (kg)').fill('21,5');
  await page.getByRole('button', { name: 'Guardar cambios' }).click();
  await expect(page.getByText('21.5kg')).toBeVisible();

  await page.getByRole('button', { name: 'Editar' }).click();
  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Elegir de la galería' }).click();
  await (await chooser).setFiles({ name: 'nala.png', mimeType: 'image/png', buffer: png });
  await expect(page.getByLabel('Foto predeterminada')).toBeVisible();

  expect(violations).toEqual([]);
});

test('Hacer foto asks the browser for the camera', async ({ page }) => {
  await openDogs(page);
  await page.getByText('Cooper').click();
  await page.getByRole('button', { name: 'Editar' }).click();

  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Hacer foto' }).click();

  const input = (await chooser).element();
  await expect.poll(() => input.getAttribute('capture')).not.toBeNull();
});

test('the status chips keep their height above the list', async ({ page }) => {
  await openDogs(page);

  const chip = await page.getByRole('radio', { name: 'Todos' }).boundingBox();
  const firstCard = await page.getByText('Bella').boundingBox();

  expect(chip!.height).toBeGreaterThanOrEqual(28);
  expect(chip!.y + chip!.height).toBeLessThanOrEqual(firstCard!.y);
});
