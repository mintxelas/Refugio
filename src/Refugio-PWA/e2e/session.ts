import type { Page } from '@playwright/test';

// The seed Manager; Staging seeds the demo password.
export const manager = { email: 'elena@havensanctuary.org', password: 'shelter123' };

export async function logIn(page: Page) {
  await page.goto('/m/');
  await page.getByLabel('Correo electrónico').fill(manager.email);
  await page.getByLabel('Contraseña').fill(manager.password);
  await page.getByText('Entrar').click();
}
