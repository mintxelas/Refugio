import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dashboardApi } from '@shared/api/dashboard';
import { dogsApi } from '@shared/api/dogs';
import { localDate } from '@shared/dates';
import { dog } from '@/test-utils/dogs';
import { medication, record } from '@/test-utils/health';
import { volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dashboard', () => ({ dashboardApi: { getUpcomingVisits: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: {
    list: jest.fn(), getMedicalRecords: jest.fn(), getMedications: jest.fn(),
    createMedicalRecord: jest.fn(), createMedication: jest.fn(),
    get: jest.fn(), getPhotos: jest.fn(), getMedicalRecord: jest.fn(), updateMedicalRecord: jest.fn(),
  },
}));

const api = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const visits = dashboardApi.getUpcomingVisits as jest.Mock;

const rex = dog(7, { name: 'Rex', breed: 'Galgo' });
const luna = dog(8, { name: 'Luna', breed: 'Mestizo' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  visits.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.list.mockResolvedValue([rex, luna]);
  visits.mockResolvedValue([]);
  api.getMedicalRecords.mockResolvedValue([record(3)]);
  api.getMedications.mockResolvedValue([medication(4)]);
});

async function openHealth(url = '/health') {
  const app = await renderRouter('./src/app', { initialUrl: url });
  await screen.findByRole('button', { name: 'Seleccionar perro' });
  return app;
}

test('upcoming visits are listed and no form shows until a dog is chosen', async () => {
  visits.mockResolvedValue([{ dogName: 'Rex', vetName: 'Dra. Ruiz', nextVisitDate: '2026-04-05T00:00:00', diagnosis: 'Revisión' }]);

  await openHealth();

  expect(screen.getByText('Próximas visitas al veterinario')).toBeOnTheScreen();
  expect(screen.getByText('Dra. Ruiz')).toBeOnTheScreen();
  expect(screen.getByText('5/4/2026')).toBeOnTheScreen();
  expect(screen.getByText('Revisión')).toBeOnTheScreen();
  expect(screen.queryByText('Añadir registro médico')).not.toBeOnTheScreen();
  expect(api.getMedicalRecords).not.toHaveBeenCalled();
});

test('a failed load of upcoming visits still shows the dogs', async () => {
  visits.mockRejectedValue(new Error('down'));

  await openHealth();

  expect(screen.queryByText('Próximas visitas al veterinario')).not.toBeOnTheScreen();
  expect(screen.queryByText('Error al cargar datos de salud.')).not.toBeOnTheScreen();
});

test('a failed load of the dogs shows the error', async () => {
  api.list.mockRejectedValue(new Error('down'));

  await renderRouter('./src/app', { initialUrl: '/health' });

  expect(await screen.findByText('Error al cargar datos de salud.')).toBeOnTheScreen();
});

test('the dogId from the dog detail selects the dog and lists its records', async () => {
  await openHealth('/health?dogId=7');

  expect(await screen.findByText('Otitis')).toBeOnTheScreen();
  expect(api.getMedicalRecords).toHaveBeenCalledWith(7);
  expect(api.getMedications).toHaveBeenCalledWith(7);
  expect(screen.getByRole('button', { name: 'Seleccionar perro' })).toHaveTextContent('Rex (Galgo)', { exact: false });
  expect(screen.getByText('Dra. Ruiz · 2/3/2026')).toBeOnTheScreen();
  expect(screen.getByText('Otix — 2 gotas')).toBeOnTheScreen();
  expect(screen.getByText('Cada 12 h · Activo')).toBeOnTheScreen();
});

test('choosing a dog loads its records and puts it in the address', async () => {
  const app = await openHealth();

  await fireEvent.press(screen.getByRole('button', { name: 'Seleccionar perro' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Luna (Mestizo)' }));

  await waitFor(() => expect(api.getMedicalRecords).toHaveBeenCalledWith(8));
  expect(app.getSearchParams()).toMatchObject({ dogId: '8' });
});

test('a medical record needs vet, diagnosis and treatment', async () => {
  await openHealth('/health?dogId=7');

  await fireEvent.press(await screen.findByRole('button', { name: 'Añadir registro' }));

  expect(screen.getByText('El nombre del veterinario es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('El diagnóstico es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('El tratamiento es obligatorio.')).toBeOnTheScreen();
  expect(api.createMedicalRecord).not.toHaveBeenCalled();
});

test('adding a medical record sends it and lists it first', async () => {
  api.createMedicalRecord.mockResolvedValue(record(9, { diagnosis: 'Sarna', vetName: 'Dr. Gil' }));
  await openHealth('/health?dogId=7');
  await screen.findByText('Otitis');

  await fireEvent.changeText(screen.getByLabelText('Veterinario'), ' Dr. Gil ');
  await fireEvent.changeText(screen.getByLabelText('Diagnóstico'), 'Sarna');
  await fireEvent.changeText(screen.getByLabelText('Tratamiento'), 'Baños');
  await fireEvent.changeText(screen.getByLabelText('Próxima visita'), '2026-05-01');
  await fireEvent.press(screen.getByRole('button', { name: 'Añadir registro' }));

  expect(await screen.findByText('Sarna')).toBeOnTheScreen();
  expect(api.createMedicalRecord).toHaveBeenCalledWith(7, {
    vetName: 'Dr. Gil', diagnosis: 'Sarna', treatment: 'Baños', notes: null, nextVisitDate: '2026-05-01',
  });
  expect(screen.getByLabelText('Veterinario')).toHaveDisplayValue('');
});

test('a failed medical record shows the error', async () => {
  api.createMedicalRecord.mockRejectedValue(new Error('down'));
  await openHealth('/health?dogId=7');

  await fireEvent.changeText(await screen.findByLabelText('Veterinario'), 'Dr. Gil');
  await fireEvent.changeText(screen.getByLabelText('Diagnóstico'), 'Sarna');
  await fireEvent.changeText(screen.getByLabelText('Tratamiento'), 'Baños');
  await fireEvent.press(screen.getByRole('button', { name: 'Añadir registro' }));

  expect(await screen.findByText('Error al añadir el registro.')).toBeOnTheScreen();
});

test('adding a medication starts today unless changed and lists it first', async () => {
  api.createMedication.mockResolvedValue(medication(10, { name: 'Ivermectina', dosage: '1 ml' }));
  await openHealth('/health?dogId=7');

  expect(await screen.findByLabelText('Fecha de inicio')).toHaveDisplayValue(localDate(new Date()));
  await fireEvent.changeText(screen.getByLabelText('Nombre'), 'Ivermectina');
  await fireEvent.changeText(screen.getByLabelText('Dosis'), '1 ml');
  await fireEvent.changeText(screen.getByLabelText('Frecuencia'), 'Semanal');
  await fireEvent.press(screen.getByRole('button', { name: 'Añadir medicamento' }));

  expect(await screen.findByText('Ivermectina — 1 ml')).toBeOnTheScreen();
  expect(api.createMedication).toHaveBeenCalledWith(7, {
    name: 'Ivermectina', dosage: '1 ml', frequency: 'Semanal', startDate: localDate(new Date()), endDate: null,
  });
});

test('a medication needs name, dosage and frequency', async () => {
  await openHealth('/health?dogId=7');

  await fireEvent.press(await screen.findByRole('button', { name: 'Añadir medicamento' }));

  expect(screen.getByText('El nombre es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('La dosis es obligatoria.')).toBeOnTheScreen();
  expect(screen.getByText('La frecuencia es obligatoria.')).toBeOnTheScreen();
  expect(api.createMedication).not.toHaveBeenCalled();
});

test('a record opened from Salud returns to the dog after saving, as the web does', async () => {
  api.getMedicalRecord.mockResolvedValue(record(3));
  api.updateMedicalRecord.mockResolvedValue(record(3));
  api.get.mockResolvedValue({ ...rex, medicalRecords: [record(3)], medications: [] });
  api.getPhotos.mockResolvedValue([]);
  await openHealth('/health?dogId=7');

  await fireEvent.press(await screen.findByRole('link', { name: 'Otitis' }));
  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(screen).toHavePathname('/dogs/7');
  expect(await screen.findByText('Galgo')).toBeOnTheScreen();
});
