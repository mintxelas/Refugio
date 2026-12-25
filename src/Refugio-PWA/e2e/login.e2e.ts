import { expect, test } from '@playwright/test';
import { logIn } from './session';

test('the PWA logs in and is styled under the production CSP', async ({ page }) => {
  const violations: string[] = [];
  page.on('console', message => {
    if (/Content Security Policy|Refused to/i.test(message.text())) violations.push(message.text());
  });

  await logIn(page);

  await expect(page.getByRole('tab', { name: 'Inicio' })).toBeVisible();
  expect(violations).toEqual([]);
});

test('the login screen gets its theme styles', async ({ page }) => {
  await page.goto('/m/');

  const title = page.getByText('Iniciar sesión');
  await expect(title).toBeVisible();
  // colors.onSurface #191c1d and typography.headlineMd 24px: only applied if react-native-web's styles load.
  await expect(title).toHaveCSS('color', 'rgb(25, 28, 29)');
  await expect(title).toHaveCSS('font-size', '24px');
  await expect.poll(() => page.evaluate(async () => {
    await document.fonts.ready;
    return [...document.fonts].some(font => font.family.includes('Montserrat') && font.status === 'loaded');
  })).toBe(true);
});
