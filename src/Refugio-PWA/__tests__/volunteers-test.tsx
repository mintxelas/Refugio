import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { volunteersApi } from '@shared/api/volunteers';
import { page } from '@/test-utils/dogs';
import { manager, volunteer } from '@/test-utils/users';
import { volunteerRow } from '@/test-utils/volunteers';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/volunteers', () => ({
  volunteersApi: { paged: jest.fn(), counts: jest.fn(), get: jest.fn(), getDeleted: jest.fn() },
}));

const api = volunteersApi as unknown as Record<keyof typeof volunteersApi, jest.Mock>;
const marta = volunteerRow(3, { name: 'Marta', role: 'Manager', status: 'Pending', email: 'marta@example.org', phone: '600123123' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.counts.mockResolvedValue({ total: 12, active: 9, pending: 2 });
  api.paged.mockResolvedValue(page([marta, volunteerRow(4, { name: 'Pablo', joinDate: '2026-05-10T00:00:00' })], 1, 2, 25));
  api.get.mockResolvedValue(marta);
});

const openVolunteers = () => renderRouter('./src/app', { initialUrl: '/volunteers' });

test('shows the counts and each volunteer', async () => {
  await openVolunteers();

  expect(await screen.findByLabelText('Total: 12')).toBeOnTheScreen();
  expect(screen.getByLabelText('Activos: 9')).toBeOnTheScreen();
  expect(screen.getByLabelText('Pendientes: 2')).toBeOnTheScreen();
  expect(screen.getByRole('link', { name: 'Marta' })).toBeOnTheScreen();
  expect(screen.getByText('Responsable · Pendiente')).toBeOnTheScreen();
  expect(screen.getByText('marta@example.org · 600123123')).toBeOnTheScreen();
  expect(screen.getByText(`Alta: ${new Date('2026-03-02T00:00:00').toLocaleDateString('es-ES')}`)).toBeOnTheScreen();
  expect(api.paged).toHaveBeenCalledWith(undefined, 1);
});

test('a status chip filters from the first page', async () => {
  await openVolunteers();
  await screen.findByRole('link', { name: 'Marta' });

  await fireEvent.press(screen.getByRole('radio', { name: 'Pendiente' }));

  await waitFor(() => expect(api.paged).toHaveBeenLastCalledWith('Pending', 1));
});

test('scrolling to the end loads the next page', async () => {
  api.paged.mockResolvedValueOnce(page([marta], 1, 2, 1)).mockResolvedValueOnce(page([volunteerRow(4, { name: 'Pablo' })], 2, 2, 1));
  await openVolunteers();
  await screen.findByRole('link', { name: 'Marta' });

  await fireEvent(screen.getByTestId('volunteers-list'), 'onEndReached');

  expect(await screen.findByRole('link', { name: 'Pablo' })).toBeOnTheScreen();
  expect(api.paged).toHaveBeenLastCalledWith(undefined, 2);
});

test('a volunteer opens its edit', async () => {
  await openVolunteers();

  await fireEvent.press(await screen.findByRole('link', { name: 'Marta' }));
  await waitFor(() => expect(screen).toHavePathname('/volunteers/3'));
});

test('Añadir voluntario opens the new form', async () => {
  await openVolunteers();

  await fireEvent.press(await screen.findByRole('button', { name: 'Añadir voluntario' }));
  await waitFor(() => expect(screen).toHavePathname('/volunteers/new'));
});

test('a failed load shows the web message', async () => {
  api.paged.mockRejectedValue(new Error('down'));
  await openVolunteers();

  expect(await screen.findByText('Error al cargar voluntarios.')).toBeOnTheScreen();
});

test.each(['/volunteers', '/volunteers/new', '/volunteers/3', '/admin/deleted', '/settings'])(
  'a volunteer opening %s lands on Inicio, as on the web', async url => {
    (authApi.me as jest.Mock).mockResolvedValue(volunteer);

    await renderRouter('./src/app', { initialUrl: url });

    await waitFor(() => expect(screen).toHavePathname('/'));
    expect(api.paged).not.toHaveBeenCalled();
    expect(api.get).not.toHaveBeenCalled();
  });
