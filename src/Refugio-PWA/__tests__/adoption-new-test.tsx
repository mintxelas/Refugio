import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { adoptionsApi } from '@shared/api/adoptions';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { adoption } from '@/test-utils/adoptions';
import { dog } from '@/test-utils/dogs';
import { volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/adoptions', () => ({ adoptionsApi: { list: jest.fn(), create: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({ dogsApi: { list: jest.fn() } }));

const api = adoptionsApi as unknown as Record<keyof typeof adoptionsApi, jest.Mock>;
const dogs = dogsApi.list as jest.Mock;

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  dogs.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.list.mockResolvedValue([]);
  dogs.mockResolvedValue([
    dog(7, { name: 'Rex', status: 'Available' }),
    dog(8, { name: 'Luna', status: 'Foster' }),
    dog(9, { name: 'Toby', status: 'Adopted' }),
    dog(10, { name: 'Kira', status: 'Medical' }),
  ]);
});

async function openNew() {
  await renderRouter('./src/app', { initialUrl: '/adoptions' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Nueva solicitud' }));
  await screen.findByRole('button', { name: 'Perro' });
}

test('only available and fostered dogs can be applied for', async () => {
  await openNew();

  await fireEvent.press(screen.getByRole('button', { name: 'Perro' }));

  expect(screen.getByRole('button', { name: 'Rex' })).toBeOnTheScreen();
  expect(screen.getByRole('button', { name: 'Luna' })).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Toby' })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Kira' })).not.toBeOnTheScreen();
});

test('an application needs a dog and an applicant', async () => {
  await openNew();

  await fireEvent.press(screen.getByRole('button', { name: 'Enviar' }));

  expect(screen.getByText('Selecciona un perro.')).toBeOnTheScreen();
  expect(screen.getByText('El nombre del solicitante es obligatorio.')).toBeOnTheScreen();
  expect(api.create).not.toHaveBeenCalled();
});

test('sending creates the application and the list shows it', async () => {
  api.create.mockResolvedValue(adoption(5, { applicantName: 'Ana' }));
  await openNew();

  await fireEvent.press(screen.getByRole('button', { name: 'Perro' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Luna' }));
  await fireEvent.press(screen.getByRole('radio', { name: 'Acogida' }));
  await fireEvent.changeText(screen.getByLabelText('Nombre del solicitante'), ' Ana ');
  await fireEvent.changeText(screen.getByLabelText('Email'), 'ana@example.org');
  await fireEvent.changeText(screen.getByLabelText('Notas'), 'Tiene jardín');
  api.list.mockResolvedValue([adoption(5, { applicantName: 'Ana' })]);
  await fireEvent.press(screen.getByRole('button', { name: 'Enviar' }));

  expect(api.create).toHaveBeenCalledWith({
    dogId: 8, applicantName: 'Ana', applicantEmail: 'ana@example.org', applicantPhone: null,
    type: 'Foster', notes: 'Tiene jardín',
  });
  await waitFor(() => expect(screen).toHavePathname('/adoptions'));
  expect(await screen.findByText('Ana')).toBeOnTheScreen();
});

test('a failed application keeps the form with the error', async () => {
  api.create.mockRejectedValue(new Error('down'));
  await openNew();

  await fireEvent.press(screen.getByRole('button', { name: 'Perro' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Rex' }));
  await fireEvent.changeText(screen.getByLabelText('Nombre del solicitante'), 'Ana');
  await fireEvent.press(screen.getByRole('button', { name: 'Enviar' }));

  expect(await screen.findByText('Error al enviar la solicitud.')).toBeOnTheScreen();
  expect(screen).toHavePathname('/adoptions/new');
});
