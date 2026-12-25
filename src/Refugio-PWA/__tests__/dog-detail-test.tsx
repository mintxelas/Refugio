import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { dog } from '@/test-utils/dogs';
import { medication, record } from '@/test-utils/health';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dashboard', () => ({ dashboardApi: { getUpcomingVisits: jest.fn().mockResolvedValue([]) } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: { get: jest.fn(), getPhotos: jest.fn(), list: jest.fn(), getMedicalRecords: jest.fn(), getMedications: jest.fn() },
}));


const api = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const otitis = record(3);
const otix = medication(4);

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.getPhotos.mockResolvedValue([]);
  api.list.mockResolvedValue([rex]);
  api.getMedicalRecords.mockResolvedValue([]);
  api.getMedications.mockResolvedValue([]);
});

const rex = dog(7, {
  name: 'Rex', breed: 'Pastor alemán', ageMonths: 30, gender: 'Male', weightKg: 28.5, status: 'Foster',
  arrivalDate: '2026-01-10T00:00:00', traits: 'Tranquilo', notes: 'Come poco',
});

async function openRex() {
  const app = await renderRouter('./src/app', { initialUrl: '/dogs/7' });
  await screen.findByText('Pastor alemán');
  return app;
}

test('the detail shows the dog facts as the web does', async () => {
  api.get.mockResolvedValue({ ...rex, medicalRecords: [], medications: [] });

  await openRex();

  expect(api.get).toHaveBeenCalledWith(7);
  expect(screen.getByText('En acogida')).toBeOnTheScreen();
  expect(screen.getByText('2a')).toBeOnTheScreen();
  expect(screen.getByText('Macho')).toBeOnTheScreen();
  expect(screen.getByText('28.5kg')).toBeOnTheScreen();
  expect(screen.getByText('10/1/2026')).toBeOnTheScreen();
  expect(screen.getByText('Tranquilo')).toBeOnTheScreen();
  expect(screen.getByText('Come poco')).toBeOnTheScreen();
  expect(screen.getByText('Sin registros médicos.')).toBeOnTheScreen();
  expect(screen.getByText('Sin medicamentos.')).toBeOnTheScreen();
});

test('medical records and medications are listed', async () => {
  api.get.mockResolvedValue({ ...rex, medicalRecords: [otitis], medications: [otix] });

  await openRex();

  expect(screen.getByText('Otitis')).toBeOnTheScreen();
  expect(screen.getByText('Dra. Ruiz · 2/3/2026')).toBeOnTheScreen();
  expect(screen.getByText('Otix — 2 gotas')).toBeOnTheScreen();
  expect(screen.getByText('Cada 12 h · Activo')).toBeOnTheScreen();
});

test('a missing dog shows the web message', async () => {
  api.get.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/dogs/7' });

  await screen.findByText('Perro no encontrado.');
});

test('Editar opens the edit form', async () => {
  api.get.mockResolvedValue(rex);
  await openRex();

  await fireEvent.press(screen.getByRole('button', { name: 'Editar' }));

  expect(screen).toHavePathname('/dogs/7/edit');
});

test('Añadir opens Salud for this dog', async () => {
  api.get.mockResolvedValue(rex);
  const app = await openRex();

  await fireEvent.press(screen.getAllByRole('button', { name: 'Añadir' })[0]);

  expect(screen).toHavePathname('/health');
  // Only dogId: after a deep link to /dogs/7 Expo Router also carries the parent's id=7 along.
  expect(app.getSearchParams()).toMatchObject({ dogId: '7' });
});
