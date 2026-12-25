import { expect, test } from '@playwright/test';
import { logIn } from './session';

test('a phone opening a web page lands on the same page in the PWA', async ({ page }) => {
  await logIn(page);
  await expect(page.getByRole('tab', { name: 'Inicio' })).toBeVisible();

  await page.goto('/dogs');

  await expect(page).toHaveURL(/\/m\/dogs$/);
  await expect(page.getByTestId('dogs-list')).toBeVisible();
});
