import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { Alert } from 'react-native';
import { ApiError } from '@shared/api/client';
import { adoptionsApi } from '@shared/api/adoptions';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { financeApi } from '@shared/api/finance';
import { volunteersApi } from '@shared/api/volunteers';
import { formatEuro } from '@shared/format';
import { dog } from '@/test-utils/dogs';
import { donation } from '@/test-utils/funds';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: {
    getDeleted: jest.fn(), restore: jest.fn(), purge: jest.fn(),
    getDeletedMedicalRecords: jest.fn(), restoreMedicalRecord: jest.fn(), purgeMedicalRecord: jest.fn(),
    getDeletedMedications: jest.fn(), restoreMedication: jest.fn(), purgeMedication: jest.fn(),
  },
}));
jest.mock('@shared/api/adoptions', () => ({ adoptionsApi: { getDeleted: jest.fn(), restore: jest.fn(), purge: jest.fn() } }));
jest.mock('@shared/api/volunteers', () => ({ volunteersApi: { getDeleted: jest.fn(), restore: jest.fn(), purge: jest.fn() } }));
jest.mock('@shared/api/finance', () => ({
  financeApi: {
    getDeletedDonations: jest.fn(), restoreDonation: jest.fn(), purgeDonation: jest.fn(),
    getDeletedExpenses: jest.fn(), restoreExpense: jest.fn(), purgeExpense: jest.fn(),
    getDeletedGoals: jest.fn(), restoreGoal: jest.fn(), purgeGoal: jest.fn(),
  },
}));

const mocks = [dogsApi, adoptionsApi, volunteersApi, financeApi].flatMap(a => Object.values(a) as jest.Mock[]);
const dogs = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');
const rex = dog(3, { name: 'Rex', breed: 'Galgo', deletedAt: '2026-01-30T00:00:00' });

beforeEach(() => {
  mocks.forEach(m => m.mockReset().mockResolvedValue([]));
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  dogs.getDeleted.mockResolvedValue([rex]);
});

const openDeleted = (tab = '') => renderRouter('./src/app', { initialUrl: `/admin/deleted${tab}` });
const deletedOn = (iso: string) => `Eliminado: ${new Date(iso).toLocaleDateString()}`;

test('opens on Perros with each record and when it was deleted', async () => {
  await openDeleted();

  expect(await screen.findByText('Rex')).toBeOnTheScreen();
  expect(screen.getByRole('radio', { name: 'Perros' })).toBeChecked();
  expect(screen.getByText('Raza: Galgo · Estado: Disponible')).toBeOnTheScreen();
  expect(screen.getByText(deletedOn('2026-01-30T00:00:00'))).toBeOnTheScreen();
});

test('a tab chip lists that kind and keeps it in the URL', async () => {
  (financeApi.getDeletedDonations as jest.Mock).mockResolvedValue([donation(4, { donorName: 'Luis', amount: 1234.5, deletedAt: '2026-02-01T00:00:00' })]);
  await openDeleted();
  await screen.findByText('Rex');

  await fireEvent.press(screen.getByRole('radio', { name: 'Donaciones' }));

  expect(await screen.findByText('Luis')).toBeOnTheScreen();
  expect(screen.getByText(`Importe: ${formatEuro(1234.5)} · Categoría: Única vez`)).toBeOnTheScreen();
  expect(screen).toHaveSearchParams({ tab: 'donations' });
});

test('restoring takes the record off the list', async () => {
  dogs.restore.mockResolvedValue(undefined);
  await openDeleted();

  await fireEvent.press(await screen.findByRole('button', { name: 'Restaurar Rex' }));

  expect(dogs.restore).toHaveBeenCalledWith(3);
  expect(await screen.findByText('No hay registros eliminados.')).toBeOnTheScreen();
});

test('a refused restore keeps the record and says why', async () => {
  dogs.restore.mockRejectedValue(new ApiError(409, 'su perro está eliminado'));
  await openDeleted();

  await fireEvent.press(await screen.findByRole('button', { name: 'Restaurar Rex' }));

  expect(await screen.findByText('No se puede completar la acción: su perro está eliminado')).toBeOnTheScreen();
  expect(screen.getByText('Rex')).toBeOnTheScreen();
});

test('purging asks first', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  dogs.purge.mockResolvedValue(undefined);
  await openDeleted();

  await fireEvent.press(await screen.findByRole('button', { name: 'Purgar Rex' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar permanentemente?');
  expect(dogs.purge).toHaveBeenCalledWith(3);
  expect(await screen.findByText('No hay registros eliminados.')).toBeOnTheScreen();
});

test('a cancelled purge does nothing', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![0].onPress?.());
  await openDeleted();

  await fireEvent.press(await screen.findByRole('button', { name: 'Purgar Rex' }));

  expect(dogs.purge).not.toHaveBeenCalled();
  expect(screen.getByText('Rex')).toBeOnTheScreen();
});

test('a medical record of a deleted dog can only be purged', async () => {
  dogs.getDeletedMedicalRecords.mockResolvedValue([{
    id: 7, dogId: 3, visitDate: '2026-01-10T00:00:00', vetName: 'Dr. Vet', diagnosis: 'Otitis', treatment: 'Gotas',
    notes: null, nextVisitDate: null, deletedAt: '2026-02-01T00:00:00', dog: rex,
  }]);
  await openDeleted('?tab=medical');

  expect(await screen.findByText('Otitis')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Restaurar Otitis' })).toBeNull();
  expect(screen.getByRole('button', { name: 'Purgar Otitis' })).toBeOnTheScreen();
});
