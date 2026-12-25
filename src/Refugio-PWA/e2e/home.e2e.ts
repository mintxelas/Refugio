import { expect, test } from '@playwright/test';
import { cspViolations } from './csp';
import { logIn } from './session';

test('Inicio shows the figures and opens the urgent medications', async ({ page }) => {
  const violations = cspViolations(page);
  await logIn(page);

  await expect(page.getByText('¡Buenos días!')).toBeVisible();
  await expect(page.getByText('Tareas pendientes')).toBeVisible();
  await expect(page.getByText('Perros recientes')).toBeVisible();
  await page.getByRole('link', { name: /^Meds urgentes: \d+$/ }).click();
  await expect(page).toHaveURL(/\/m\/health\/urgent-medications$/);
  expect(violations).toEqual([]);
});

test('completing a task takes it off Inicio', async ({ page }) => {
  await logIn(page);
  const first = page.getByRole('button', { name: /^Marcar completada: / }).first();
  const label = await first.getAttribute('aria-label');

  await first.click();

  await expect(page.getByRole('button', { name: label! })).toHaveCount(0);
});

test('the figures fit two by two on the phone screen', async ({ page }) => {
  await logIn(page);

  const card = await page.getByRole('link', { name: /^Nuevas adopciones: \d+$/ }).boundingBox();
  const width = page.viewportSize()!.width;
  expect(card!.x + card!.width).toBeLessThanOrEqual(width - 16);
  expect(card!.x).toBeGreaterThan(width / 3);
});

test('Informes shows the year and moves between years', async ({ page }) => {
  const violations = cspViolations(page);
  const year = new Date().getFullYear();
  await logIn(page);
  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByRole('button', { name: 'Informes' }).click();

  await expect(page.getByText(`Conversión de adopciones ${year}`)).toBeVisible();
  await page.getByRole('button', { name: 'Año anterior' }).click();
  await expect(page).toHaveURL(new RegExp(`/m/reports\\?year=${year - 1}$`));
  await expect(page.getByText(`Conversión de adopciones ${year - 1}`)).toBeVisible();
  expect(violations).toEqual([]);
});
