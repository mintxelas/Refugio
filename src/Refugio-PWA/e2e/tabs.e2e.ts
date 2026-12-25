import { expect, test } from '@playwright/test';
import { logIn } from './session';

const tabs: [string, string][] = [
  ['Perros', '/m/dogs'],
  ['Adopciones', '/m/adoptions'],
  ['Fondos', '/m/funds'],
  ['Más', '/m/more'],
  ['Inicio', '/m/'],
];

test('login, visit each tab, logout', async ({ page }) => {
  await logIn(page);

  for (const [name, path] of tabs) {
    await page.getByRole('tab', { name }).click();
    await expect(page).toHaveURL(new RegExp(`${path}$`));
  }

  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByText('Cerrar sesión').click();
  await expect(page.getByText('Iniciar sesión')).toBeVisible();
  await page.reload();
  await expect(page.getByText('Iniciar sesión')).toBeVisible();
});

test('the tab icons draw with the Material Symbols font', async ({ page }) => {
  await logIn(page);

  await expect(page.getByRole('tab', { name: 'Perros' })).toBeVisible();
  await expect.poll(() => page.evaluate(async () => {
    await document.fonts.ready;
    return [...document.fonts].some(font => font.family.includes('Material Symbols') && font.status === 'loaded');
  })).toBe(true);
});

test('Cambiar contraseña opens from Más with a way back', async ({ page }) => {
  await logIn(page);

  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByText('Cambiar contraseña').click();
  await expect(page).toHaveURL(/\/m\/change-password$/);
  await expect(page.getByLabel('Contraseña actual')).toBeVisible();

  await page.goBack();
  await expect(page).toHaveURL(/\/m\/more$/);
});

test('no tab label is clipped', async ({ page }) => {
  await logIn(page);

  for (const name of ['Inicio', 'Perros', 'Adopciones', 'Fondos', 'Más']) {
    const label = page.getByRole('tab', { name }).getByText(name, { exact: true });
    const clipped = await label.evaluate(el => el.scrollHeight > el.clientHeight || el.scrollWidth > el.clientWidth);
    expect(clipped, name).toBe(false);
  }
});
