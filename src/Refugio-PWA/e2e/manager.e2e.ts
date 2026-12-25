import { expect, test, type Page } from '@playwright/test';
import { cspViolations } from './csp';
import { logIn } from './session';

// A 1x1 PNG: the server checks the magic bytes, not the size.
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==', 'base64');

async function openMore(page: Page, entry: string) {
  await logIn(page);
  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByRole('button', { name: entry }).click();
}

async function addVolunteer(page: Page, name: string, email: string, password: string) {
  await openMore(page, 'Voluntarios');
  await page.getByRole('button', { name: 'Añadir voluntario' }).click();
  await page.getByRole('textbox', { name: 'Nombre' }).fill(name);
  await page.getByRole('textbox', { name: 'Email' }).fill(email);
  await page.getByRole('switch', { name: 'Puede iniciar sesión' }).click();
  await page.getByRole('textbox', { name: 'Contraseña' }).fill(password);
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page).toHaveURL(/\/m\/volunteers$/);
}

test('a Manager adds a volunteer who can log in but not reach Manager screens', async ({ page }) => {
  const violations = cspViolations(page);
  const stamp = Date.now();
  const email = `lucia${stamp}@example.org`;
  await addVolunteer(page, `Lucía ${stamp}`, email, 'secreto123');
  await expect(page.getByRole('link', { name: `Lucía ${stamp}` })).toBeVisible();
  expect(violations).toEqual([]);

  await page.goto('/m/more');
  await page.getByRole('button', { name: 'Cerrar sesión' }).click();
  await page.getByLabel('Correo electrónico').fill(email);
  await page.getByLabel('Contraseña').fill('secreto123');
  await page.getByText('Entrar').click();
  await page.getByRole('tab', { name: 'Más' }).click();
  await expect(page.getByRole('button', { name: 'Calendario' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Voluntarios' })).toHaveCount(0);

  await page.goto('/m/volunteers');
  await expect(page).toHaveURL(/\/m\/?$/);
});

test('a deleted donation comes back from Eliminados', async ({ page }) => {
  const donor = `Restaurado ${Date.now()}`;
  await logIn(page);
  await page.getByRole('tab', { name: 'Fondos' }).click();
  await page.getByRole('button', { name: 'Añadir' }).click();
  await page.getByLabel('Nombre del donante').fill(donor);
  await page.getByLabel('Importe').fill('15');
  await page.getByRole('button', { name: 'Guardar' }).click();
  page.once('dialog', dialog => dialog.accept());
  await page.getByRole('button', { name: `Eliminar ${donor}` }).click();
  await expect(page.getByRole('link', { name: donor })).toHaveCount(0);

  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByRole('button', { name: 'Eliminados' }).click();
  await page.getByRole('radio', { name: 'Donaciones' }).click();
  await expect(page).toHaveURL(/\/m\/admin\/deleted\?tab=donations$/);
  await page.getByRole('button', { name: `Restaurar ${donor}` }).click();
  await expect(page.getByRole('button', { name: `Restaurar ${donor}` })).toHaveCount(0);

  await page.goto('/m/funds?tab=donations');
  await expect(page.getByRole('link', { name: donor })).toBeVisible();
});

test('Ajustes saves the name, takes a PNG logo and downloads the backup', async ({ page }) => {
  const violations = cspViolations(page);
  await openMore(page, 'Ajustes');
  const name = page.getByRole('textbox', { name: 'Nombre del refugio' });
  const original = await name.inputValue();

  await name.fill(`${original} PWA`);
  await page.getByRole('button', { name: 'Guardar configuración' }).click();
  await expect(page.getByText('Configuración guardada correctamente.')).toBeVisible();
  await name.fill(original);
  await page.getByRole('button', { name: 'Guardar configuración' }).click();

  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Subir logotipo' }).click();
  await (await chooser).setFiles({ name: 'logo.png', mimeType: 'image/png', buffer: png });
  await expect(page.getByRole('img', { name: 'logo' })).toBeVisible();

  const backup = page.context().waitForEvent('response', r => r.url().endsWith('/api/settings/backup'));
  await page.getByRole('button', { name: 'Descargar copia de seguridad' }).click();
  const response = await backup;
  expect(response.status()).toBe(200);
  expect(response.headers()['content-type']).toContain('zip');
  expect(violations).toEqual([]);
});

test('the volunteer counts fit their boxes on the phone screen', async ({ page }) => {
  await openMore(page, 'Voluntarios');

  const box = await page.getByLabel(/^Pendientes: \d+$/).boundingBox();
  const label = await page.getByLabel(/^Pendientes: \d+$/).getByText('Pendientes').boundingBox();
  expect(label!.x).toBeGreaterThanOrEqual(box!.x);
  expect(label!.x + label!.width).toBeLessThanOrEqual(box!.x + box!.width);
});
