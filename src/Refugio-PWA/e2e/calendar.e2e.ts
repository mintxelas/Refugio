import { expect, test, type Page } from '@playwright/test';
import { localDate } from '../../Refugio.Web/ClientApp/src/dates';
import { addDays, startOfWeek } from '../../Refugio.Web/ClientApp/src/week';
import { cspViolations } from './csp';
import { logIn } from './session';

const nextMonday = addDays(startOfWeek(new Date()), 7);
const wednesday = addDays(nextMonday, 2);
const dayTab = (d: Date) => d.toLocaleDateString('es-ES', { weekday: 'long', day: 'numeric', month: 'long' });

async function openNextWeek(page: Page) {
  await logIn(page);
  await page.getByRole('tab', { name: 'Más' }).click();
  await page.getByRole('button', { name: 'Calendario' }).click();
  await page.getByRole('button', { name: 'Semana siguiente' }).click();
  await expect(page).toHaveURL(new RegExp(`/m/calendar\\?week=${localDate(nextMonday)}$`));
}

test('add an event on a day, rename it, then delete it', async ({ page }) => {
  const violations = cspViolations(page);
  const title = `Paseo ${Date.now()}`;
  await openNextWeek(page);

  await page.getByRole('tab', { name: dayTab(wednesday) }).click();
  await page.getByRole('button', { name: 'Nuevo evento' }).click();
  await expect(page.getByRole('textbox', { name: 'Inicio' })).toHaveValue(`${localDate(wednesday)}T09:00`);
  await page.getByRole('textbox', { name: 'Título' }).fill(title);
  await page.getByRole('textbox', { name: 'Fin' }).fill(`${localDate(wednesday)}T11:30`);
  await page.getByRole('button', { name: 'Guardar' }).click();
  await expect(page).toHaveURL(new RegExp(`/m/calendar\\?week=${localDate(nextMonday)}$`));

  await page.getByRole('tab', { name: dayTab(wednesday) }).click();
  await page.getByRole('link', { name: title }).click();
  await expect(page.getByRole('textbox', { name: 'Fin' })).toHaveValue(`${localDate(wednesday)}T11:30`);
  await page.getByRole('textbox', { name: 'Título' }).fill(`${title} largo`);
  await page.getByRole('button', { name: 'Guardar' }).click();
  await page.getByRole('tab', { name: dayTab(wednesday) }).click();
  await expect(page.getByRole('link', { name: `${title} largo` })).toBeVisible();

  await page.getByRole('link', { name: `${title} largo` }).click();
  page.once('dialog', dialog => dialog.accept());
  await page.getByRole('button', { name: 'Eliminar' }).click();
  await page.getByRole('tab', { name: dayTab(wednesday) }).click();
  await expect(page.getByText('No hay eventos este día.')).toBeVisible();
  expect(violations).toEqual([]);
});

test('the week strip fits on the phone screen', async ({ page }) => {
  await openNextWeek(page);

  const sunday = await page.getByRole('tab', { name: dayTab(addDays(nextMonday, 6)) }).boundingBox();
  const width = page.viewportSize()!.width;
  expect(sunday!.x + sunday!.width).toBeLessThanOrEqual(width - 16);
});
