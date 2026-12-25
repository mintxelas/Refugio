import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dashboardApi } from '@shared/api/dashboard';
import { dogsApi } from '@shared/api/dogs';
import type { UrgentMedicationDto } from '@shared/types';
import { medication } from '@/test-utils/health';
import { volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dashboard', () => ({ dashboardApi: { getUrgentMedications: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({ dogsApi: { getMedication: jest.fn() } }));

const urgent = dashboardApi.getUrgentMedications as jest.Mock;
const ending = (overrides: Partial<UrgentMedicationDto> = {}): UrgentMedicationDto => ({
  dogId: 7, dogName: 'Rex', medicationId: 4, name: 'Otix', dosage: '2 gotas', frequency: 'Cada 12 h',
  endDate: '2026-12-27T00:00:00', ...overrides,
});

beforeEach(() => {
  urgent.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  (dogsApi.getMedication as jest.Mock).mockResolvedValue(medication(4));
});

const open = () => renderRouter('./src/app', { initialUrl: '/health/urgent-medications' });

test('medications ending soon are listed with their end date', async () => {
  urgent.mockResolvedValue([ending(), ending({ medicationId: 5, dogName: 'Luna', name: 'Apoquel', endDate: null })]);

  await open();

  expect(await screen.findByText('Rex — Otix')).toBeOnTheScreen();
  expect(screen.getByText('Perros con medicación activa que finaliza en los próximos 3 días.')).toBeOnTheScreen();
  expect(screen.getByText('2 gotas · Cada 12 h · Finaliza el 27/12/2026')).toBeOnTheScreen();
  expect(screen.getByText('Luna — Apoquel')).toBeOnTheScreen();
  expect(screen.getByText('2 gotas · Cada 12 h')).toBeOnTheScreen();
});

test('a medication opens its edit form', async () => {
  urgent.mockResolvedValue([ending()]);
  await open();

  await fireEvent.press(await screen.findByRole('link', { name: 'Rex — Otix' }));

  expect(screen).toHavePathname('/dogs/7/medications/4');
});

test('no urgent medications shows the web message', async () => {
  urgent.mockResolvedValue([]);

  await open();

  expect(await screen.findByText('No hay medicamentos urgentes.')).toBeOnTheScreen();
});

test('a failed load shows the error', async () => {
  urgent.mockRejectedValue(new Error('down'));

  await open();

  expect(await screen.findByText('Error al cargar los medicamentos urgentes.')).toBeOnTheScreen();
});
