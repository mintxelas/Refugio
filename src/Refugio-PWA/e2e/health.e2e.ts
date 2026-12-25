import { expect, test, type Page } from '@playwright/test';
import { cspViolations } from './csp';
import { logIn } from './session';

async function openHealthFor(page: Page, dog: string) {
  await logIn(page);
  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByRole('button', { name: 'Salud' }).click();
  await page.getByRole('button', { name: 'Seleccionar perro' }).click();
  await page.getByRole('button', { name: new RegExp(`^${dog} \\(`) }).click();
  await expect(page).toHaveURL(/\/m\/health\?dogId=\d+$/);
}

test('add a medical record in Salud and edit it', async ({ page }) => {
  const violations = cspViolations(page);
  const diagnosis = `Otitis ${Date.now()}`;
  await openHealthFor(page, 'Cooper');

  await page.getByLabel('Veterinario').fill('Dra. Ruiz');
  await page.getByLabel('Diagnóstico').fill(diagnosis);
  await page.getByLabel('Tratamiento').fill('Gotas');
  await expect(page.getByLabel('Próxima visita')).toHaveAttribute('type', 'date');
  await page.getByLabel('Próxima visita').fill('2027-01-15');
  await page.getByRole('button', { name: 'Añadir registro' }).click();

  await page.getByRole('link', { name: diagnosis }).click();
  // Salud stays mounted, hidden, under the edit screen: getByRole skips its fields, getByLabel would not.
  await expect(page.getByRole('textbox', { name: 'Próxima visita' })).toHaveValue('2027-01-15');
  await page.getByRole('textbox', { name: 'Tratamiento' }).fill('Gotas y collar');
  await page.getByRole('button', { name: 'Guardar' }).click();

  await expect(page).toHaveURL(/\/m\/dogs\/\d+$/);
  await expect(page.getByRole('heading', { name: 'Cooper' })).toBeVisible();
  await expect(page.getByRole('link', { name: diagnosis })).toBeVisible();
  expect(violations).toEqual([]);
});

test('add a medication and switch it off', async ({ page }) => {
  const violations = cspViolations(page);
  const name = `Otix ${Date.now()}`;
  await openHealthFor(page, 'Cooper');

  await page.getByLabel('Nombre').fill(name);
  await page.getByLabel('Dosis').fill('2 gotas');
  await page.getByLabel('Frecuencia').fill('Cada 12 h');
  await page.getByRole('button', { name: 'Añadir medicamento' }).click();

  await page.getByRole('link', { name: `${name} — 2 gotas` }).click();
  await expect(page.getByRole('switch', { name: 'Activo' })).toBeChecked();
  await page.getByRole('switch', { name: 'Activo' }).click();
  await page.getByRole('button', { name: 'Guardar' }).click();

  await expect(page).toHaveURL(/\/m\/dogs\/\d+$/);
  await expect(page.getByRole('link', { name: `${name} — 2 gotas` })).toContainText('Inactivo');
  expect(violations).toEqual([]);
});
