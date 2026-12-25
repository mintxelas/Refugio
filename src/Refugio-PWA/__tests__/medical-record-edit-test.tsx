import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { Alert } from 'react-native';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { dog } from '@/test-utils/dogs';
import { record } from '@/test-utils/health';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: {
    get: jest.fn(), getPhotos: jest.fn(), getMedicalRecord: jest.fn(), updateMedicalRecord: jest.fn(),
    deleteMedicalRecord: jest.fn(),
  },
}));

const api = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const otitis = record(3, { notes: 'Oído izquierdo', nextVisitDate: '2026-04-01T00:00:00' });
const alert = jest.spyOn(Alert, 'alert');

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.get.mockResolvedValue({ ...dog(7, { name: 'Rex' }), medicalRecords: [otitis], medications: [] });
  api.getPhotos.mockResolvedValue([]);
  api.getMedicalRecord.mockResolvedValue(otitis);
});

async function openFromDetail() {
  await renderRouter('./src/app', { initialUrl: '/dogs/7' });
  await fireEvent.press(await screen.findByRole('link', { name: 'Otitis' }));
  await screen.findByDisplayValue('Dra. Ruiz');
}

test('the detail opens the record with its values', async () => {
  await openFromDetail();

  expect(screen).toHavePathname('/dogs/7/medical/3');
  expect(api.getMedicalRecord).toHaveBeenCalledWith(3);
  expect(screen.getByLabelText('Fecha de visita')).toHaveDisplayValue('2026-03-02');
  expect(screen.getByLabelText('Próxima visita')).toHaveDisplayValue('2026-04-01');
  expect(screen.getByLabelText('Diagnóstico')).toHaveDisplayValue('Otitis');
  expect(screen.getByLabelText('Tratamiento')).toHaveDisplayValue('Gotas');
  expect(screen.getByLabelText('Notas')).toHaveDisplayValue('Oído izquierdo');
});

test('a missing record shows the web message', async () => {
  api.getMedicalRecord.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/dogs/7/medical/3' });

  expect(await screen.findByText('Registro no encontrado.')).toBeOnTheScreen();
});

test('saving sends the edit and returns to the dog', async () => {
  api.updateMedicalRecord.mockResolvedValue(otitis);
  await openFromDetail();

  await fireEvent.changeText(screen.getByLabelText('Tratamiento'), ' Gotas y collar ');
  await fireEvent.changeText(screen.getByLabelText('Notas'), '');
  await fireEvent.changeText(screen.getByLabelText('Próxima visita'), '');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.updateMedicalRecord).toHaveBeenCalledWith(3, {
    vetName: 'Dra. Ruiz', diagnosis: 'Otitis', treatment: 'Gotas y collar', notes: null,
    visitDate: '2026-03-02', nextVisitDate: null,
  });
  expect(screen).toHavePathname('/dogs/7');
});

test('saving needs the mandatory fields', async () => {
  await openFromDetail();

  await fireEvent.changeText(screen.getByLabelText('Veterinario'), ' ');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El nombre del veterinario es obligatorio.')).toBeOnTheScreen();
  expect(api.updateMedicalRecord).not.toHaveBeenCalled();
});

test('a failed save shows the error', async () => {
  api.updateMedicalRecord.mockRejectedValue(new Error('down'));
  await openFromDetail();

  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});

test('a Manager deletes the record after confirming', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.deleteMedicalRecord.mockResolvedValue(undefined);
  await openFromDetail();

  await fireEvent.press(screen.getByRole('button', { name: 'Eliminar' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar este registro?');
  expect(api.deleteMedicalRecord).toHaveBeenCalledWith(3);
  expect(screen).toHavePathname('/dogs/7');
});

test('a volunteer cannot delete a record', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);

  await openFromDetail();

  expect(screen.queryByRole('button', { name: 'Eliminar' })).not.toBeOnTheScreen();
});
