import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { eventsApi } from '@shared/api/events';
import { localDate } from '@shared/dates';
import { startOfWeek, weekRange } from '@shared/week';
import { shelterEvent } from '@/test-utils/events';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/events', () => ({ eventsApi: { list: jest.fn(), get: jest.fn() } }));

const list = eventsApi.list as jest.Mock;
const mondayVisit = shelterEvent(1, { title: 'Visita veterinario', startDateTime: '2026-12-07T09:30:00', location: 'Clínica' });
const wednesdayFair = shelterEvent(2, { title: 'Feria de adopción', startDateTime: '2026-12-09T17:00:00' });

beforeEach(() => {
  list.mockReset();
  (eventsApi.get as jest.Mock).mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  list.mockResolvedValue([mondayVisit, wednesdayFair]);
});

const openWeek = () => renderRouter('./src/app', { initialUrl: '/calendar?week=2026-12-07' });

test('asks for the week in local bounds and shows its month', async () => {
  await openWeek();

  expect(await screen.findByText('diciembre de 2026')).toBeOnTheScreen();
  expect(list).toHaveBeenCalledWith('2026-12-07T00:00:00', '2026-12-14T00:00:00');
  expect(screen.getAllByRole('tab')).toHaveLength(7);
});

test('a week that is not this one opens on its Monday', async () => {
  await openWeek();

  expect(await screen.findByRole('tab', { name: 'lunes, 7 de diciembre' })).toBeSelected();
  expect(screen.getByText('Visita veterinario')).toBeOnTheScreen();
  expect(screen.getByText('9:30 · Clínica')).toBeOnTheScreen();
  expect(screen.queryByText('Feria de adopción')).toBeNull();
});

test('choosing a day shows that day\'s events', async () => {
  await openWeek();

  await fireEvent.press(await screen.findByRole('tab', { name: 'miércoles, 9 de diciembre' }));

  expect(screen.getByText('Feria de adopción')).toBeOnTheScreen();
  expect(screen.queryByText('Visita veterinario')).toBeNull();
});

test('a day with no events says so', async () => {
  await openWeek();

  await fireEvent.press(await screen.findByRole('tab', { name: 'martes, 8 de diciembre' }));

  expect(screen.getByText('No hay eventos este día.')).toBeOnTheScreen();
});

test('the arrows move a week and keep it in the URL', async () => {
  await openWeek();
  await screen.findByText('Visita veterinario');

  await fireEvent.press(screen.getByRole('button', { name: 'Semana siguiente' }));
  await waitFor(() => expect(list).toHaveBeenLastCalledWith('2026-12-14T00:00:00', '2026-12-21T00:00:00'));
  expect(screen).toHaveSearchParams({ week: '2026-12-14' });

  await fireEvent.press(screen.getByRole('button', { name: 'Semana anterior' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Semana anterior' }));
  await waitFor(() => expect(list).toHaveBeenLastCalledWith('2026-11-30T00:00:00', '2026-12-07T00:00:00'));
  expect(await screen.findByText('noviembre de 2026')).toBeOnTheScreen();
});

test('with no week it opens on today in this week', async () => {
  list.mockResolvedValue([]);
  await renderRouter('./src/app', { initialUrl: '/calendar' });

  const { from, to } = weekRange(startOfWeek(new Date()));
  await waitFor(() => expect(list).toHaveBeenCalledWith(from, to));
  const today = new Date().toLocaleDateString('es-ES', { weekday: 'long', day: 'numeric', month: 'long' });
  expect(await screen.findByRole('tab', { name: today })).toBeSelected();
});

test('an event opens its edit screen', async () => {
  (eventsApi.get as jest.Mock).mockResolvedValue(mondayVisit);
  await openWeek();

  await fireEvent.press(await screen.findByRole('link', { name: 'Visita veterinario' }));

  await waitFor(() => expect(screen).toHavePathname('/calendar/events/1'));
});

test('Nuevo evento starts on the chosen day', async () => {
  await openWeek();
  await fireEvent.press(await screen.findByRole('tab', { name: 'martes, 8 de diciembre' }));

  await fireEvent.press(screen.getByRole('button', { name: 'Nuevo evento' }));

  await waitFor(() => expect(screen).toHavePathname('/calendar/events/new'));
  expect(screen).toHaveSearchParams({ date: localDate(new Date(2026, 11, 8)) });
});

test('a failed load shows the error', async () => {
  list.mockRejectedValue(new Error('down'));
  await openWeek();

  expect(await screen.findByText('Error al cargar los datos.')).toBeOnTheScreen();
});
