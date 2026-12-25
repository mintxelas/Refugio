import { fireEvent, renderRouter, screen, waitFor, within } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dashboardApi } from '@shared/api/dashboard';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dashboard', () => ({ dashboardApi: { getAdoptionConversion: jest.fn(), getShelterStay: jest.fn() } }));

const conversion = dashboardApi.getAdoptionConversion as jest.Mock;
const stay = dashboardApi.getShelterStay as jest.Mock;

beforeEach(() => {
  conversion.mockReset();
  stay.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  conversion.mockResolvedValue({ monthly: [{ month: 3, applied: 4, finalized: 2 }], totalApplied: 4, totalFinalized: 2 });
  stay.mockResolvedValue({ byBreed: [{ breed: 'Mestizo', avgDays: 12.25, count: 5 }, { breed: 'Galgo', avgDays: 40, count: 2 }] });
});

test('opens on this year with its conversion totals', async () => {
  const year = new Date().getFullYear();
  await renderRouter('./src/app', { initialUrl: '/reports' });

  expect(await screen.findByText(`Conversión de adopciones ${year}`)).toBeOnTheScreen();
  expect(conversion).toHaveBeenCalledWith(year);
  expect(screen.getByText('Solicitadas: 4')).toBeOnTheScreen();
  expect(screen.getByText('Finalizadas: 2')).toBeOnTheScreen();
});

test('shows every month, with the figures of the months that have them', async () => {
  await renderRouter('./src/app', { initialUrl: '/reports?year=2025' });

  expect(await screen.findByLabelText('Mar: 4 solicitadas, 2 finalizadas')).toBeOnTheScreen();
  expect(screen.getByLabelText('Ene: 0 solicitadas, 0 finalizadas')).toBeOnTheScreen();
  expect(screen.getByLabelText('Dic: 0 solicitadas, 0 finalizadas')).toBeOnTheScreen();
});

test('the arrows change the year and keep it in the URL', async () => {
  await renderRouter('./src/app', { initialUrl: '/reports?year=2025' });
  await screen.findByText('Conversión de adopciones 2025');

  await fireEvent.press(screen.getByRole('button', { name: 'Año anterior' }));
  await waitFor(() => expect(conversion).toHaveBeenLastCalledWith(2024));
  expect(screen).toHaveSearchParams({ year: '2024' });

  await fireEvent.press(screen.getByRole('button', { name: 'Año siguiente' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Año siguiente' }));
  await waitFor(() => expect(conversion).toHaveBeenLastCalledWith(2026));
  expect(await screen.findByText('Conversión de adopciones 2026')).toBeOnTheScreen();
});

test('lists the stay by breed, longest first', async () => {
  await renderRouter('./src/app', { initialUrl: '/reports' });

  const rows = await screen.findAllByTestId('breed-row');
  expect(rows.map(r => within(r).getAllByRole('text').map(t => t.props.children))).toEqual([
    ['Galgo', '40.0', 2],
    ['Mestizo', '12.3', 5],
  ]);
});

test('with no stays the breed table is hidden', async () => {
  stay.mockResolvedValue({ byBreed: [] });
  await renderRouter('./src/app', { initialUrl: '/reports' });

  await screen.findByText('Solicitadas: 4');
  expect(screen.queryByText('Estancia media en el refugio por raza')).toBeNull();
});

test('a failed load shows the error', async () => {
  conversion.mockRejectedValue(new Error('down'));
  await renderRouter('./src/app', { initialUrl: '/reports' });

  expect(await screen.findByText('Error al cargar los datos.')).toBeOnTheScreen();
});
