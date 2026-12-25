import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { dog } from '@/test-utils/dogs';
import { medication } from '@/test-utils/health';
import { volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: { get: jest.fn(), getPhotos: jest.fn(), getMedication: jest.fn(), updateMedication: jest.fn() },
}));

const api = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const otix = medication(4, { endDate: '2026-03-20T00:00:00' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.get.mockResolvedValue({ ...dog(7, { name: 'Rex' }), medicalRecords: [], medications: [otix] });
  api.getPhotos.mockResolvedValue([]);
  api.getMedication.mockResolvedValue(otix);
});

async function openFromDetail() {
  await renderRouter('./src/app', { initialUrl: '/dogs/7' });
  await fireEvent.press(await screen.findByRole('link', { name: 'Otix — 2 gotas' }));
  await screen.findByDisplayValue('Otix');
}

test('the detail opens the medication with its values', async () => {
  await openFromDetail();

  expect(screen).toHavePathname('/dogs/7/medications/4');
  expect(api.getMedication).toHaveBeenCalledWith(4);
  expect(screen.getByLabelText('Dosis')).toHaveDisplayValue('2 gotas');
  expect(screen.getByLabelText('Frecuencia')).toHaveDisplayValue('Cada 12 h');
  expect(screen.getByLabelText('Fecha de inicio')).toHaveDisplayValue('2026-03-02');
  expect(screen.getByLabelText('Fecha de fin')).toHaveDisplayValue('2026-03-20');
  expect(screen.getByRole('switch', { name: 'Activo' })).toBeChecked();
});

test('a missing medication shows the web message', async () => {
  api.getMedication.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/dogs/7/medications/4' });

  expect(await screen.findByText('Medicamento no encontrado.')).toBeOnTheScreen();
});

test('saving sends the edit, active flag included, and returns to the dog', async () => {
  api.updateMedication.mockResolvedValue(otix);
  await openFromDetail();

  await fireEvent.changeText(screen.getByLabelText('Dosis'), ' 3 gotas ');
  await fireEvent.changeText(screen.getByLabelText('Fecha de fin'), '');
  await fireEvent(screen.getByRole('switch', { name: 'Activo' }), 'valueChange', false);
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.updateMedication).toHaveBeenCalledWith(4, {
    name: 'Otix', dosage: '3 gotas', frequency: 'Cada 12 h', startDate: '2026-03-02', endDate: null, isActive: false,
  });
  expect(screen).toHavePathname('/dogs/7');
});

test('saving needs the mandatory fields', async () => {
  await openFromDetail();

  await fireEvent.changeText(screen.getByLabelText('Frecuencia'), '');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('La frecuencia es obligatoria.')).toBeOnTheScreen();
  expect(api.updateMedication).not.toHaveBeenCalled();
});

test('a failed save shows the error', async () => {
  api.updateMedication.mockRejectedValue(new Error('down'));
  await openFromDetail();

  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});
