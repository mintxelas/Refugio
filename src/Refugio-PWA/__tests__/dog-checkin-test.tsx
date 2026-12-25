import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { localDate } from '@shared/dates';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import { dog } from '@/test-utils/dogs';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({ dogsApi: { create: jest.fn(), get: jest.fn(), getPhotos: jest.fn() } }));

const create = dogsApi.create as jest.Mock;

beforeEach(() => {
  create.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  (dogsApi.get as jest.Mock).mockResolvedValue(dog(42, { name: 'Nala', breed: 'Galgo' }));
  (dogsApi.getPhotos as jest.Mock).mockResolvedValue([]);
});

async function openCheckin() {
  await renderRouter('./src/app', { initialUrl: '/dogs/new' });
  await screen.findByLabelText('Nombre');
}

async function fill(fields: Record<string, string>) {
  for (const [label, value] of Object.entries(fields)) await fireEvent.changeText(screen.getByLabelText(label), value);
}

const register = () => fireEvent.press(screen.getByRole('button', { name: 'Registrar' }));

test('the web rules block an incomplete form', async () => {
  await openCheckin();

  await register();

  expect(screen.getByText('El nombre es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('La raza es obligatoria.')).toBeOnTheScreen();
  expect(screen.getByText('La edad debe ser un número no negativo.')).toBeOnTheScreen();
  expect(screen.getByText('El peso debe ser mayor que 0.')).toBeOnTheScreen();
  expect(create).not.toHaveBeenCalled();
});

test('the Arrival date is mandatory', async () => {
  await openCheckin();
  await fill({ 'Nombre': 'Nala', 'Raza': 'Galgo', 'Edad (meses)': '14', 'Peso (kg)': '20', 'Fecha de entrada': '' });

  await register();

  expect(screen.getByText('La fecha de entrada es obligatoria.')).toBeOnTheScreen();
  expect(create).not.toHaveBeenCalled();
});

test('a valid check in creates the dog and opens it', async () => {
  create.mockResolvedValue(dog(42));
  await openCheckin();
  await fill({ 'Nombre': ' Nala ', 'Raza': 'Galgo', 'Edad (meses)': '14', 'Peso (kg)': '20.5', 'Características': 'Tímida' });
  await fireEvent.press(screen.getByRole('radio', { name: 'Hembra' }));

  await register();

  expect(create).toHaveBeenCalledWith({
    name: 'Nala', breed: 'Galgo', ageMonths: 14, gender: 'Female', weightKg: 20.5,
    traits: 'Tímida', notes: null, arrivalDate: localDate(new Date()),
  });
  await screen.findByText('Galgo');
  expect(screen).toHavePathname('/dogs/42');
});

test('a decimal comma, as Spanish keyboards type it, is the decimal point', async () => {
  create.mockResolvedValue(dog(42));
  await openCheckin();
  await fill({ 'Nombre': 'Nala', 'Raza': 'Galgo', 'Edad (meses)': '14', 'Peso (kg)': '12,5' });

  await register();

  expect(create).toHaveBeenCalledWith(expect.objectContaining({ weightKg: 12.5 }));
});

test('a server failure shows the web message', async () => {
  create.mockRejectedValue(new Error('down'));
  await openCheckin();
  await fill({ 'Nombre': 'Nala', 'Raza': 'Galgo', 'Edad (meses)': '14', 'Peso (kg)': '20' });

  await register();

  await screen.findByText('Error al registrar el perro. Inténtalo de nuevo.');
});
