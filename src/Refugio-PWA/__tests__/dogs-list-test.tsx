import { fireEvent, renderRouter, screen, within } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import { dogsApi } from '@shared/api/dogs';
import { dog, page, range } from '@/test-utils/dogs';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({ dogsApi: { paged: jest.fn(), get: jest.fn(), getPhotos: jest.fn() } }));

const paged = dogsApi.paged as jest.Mock;

beforeEach(() => {
  // Not jest.resetAllMocks: it also wipes the jest-expo setup mocks and the router then fails to render.
  paged.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
});

async function openDogs() {
  await renderRouter('./src/app', { initialUrl: '/dogs' });
}

test('the first page shows each dog with breed, age, sex and status', async () => {
  paged.mockResolvedValue(page([dog(1, { name: 'Luna', breed: 'Beagle', ageMonths: 8, gender: 'Female', status: 'Medical' })], 1, 1));

  await openDogs();

  await screen.findByText('Luna');
  expect(screen.getByText('Beagle')).toBeOnTheScreen();
  expect(screen.getByText('8m · Hembra')).toBeOnTheScreen();
  expect(within(screen.getByTestId('dogs-list')).getByText('Médico')).toBeOnTheScreen();
  expect(paged).toHaveBeenCalledWith(undefined, undefined, 1);
});

test('reaching the end loads the next page and appends it', async () => {
  // Small pages: FlatList renders only its first items in tests, and paging depends on the total alone.
  paged.mockResolvedValueOnce(page(range(1, 3), 1, 5, 3)).mockResolvedValueOnce(page(range(4, 2), 2, 5, 3));
  await openDogs();
  await screen.findByText('Perro 1');

  await fireEvent(screen.getByTestId('dogs-list'), 'endReached');

  await screen.findByText('Perro 5');
  expect(paged).toHaveBeenLastCalledWith(undefined, undefined, 2);
  expect(screen.getByText('Perro 1')).toBeOnTheScreen();
});

test('the end of the last page loads nothing more', async () => {
  paged.mockResolvedValue(page(range(1, 3), 1, 3));
  await openDogs();
  await screen.findByText('Perro 3');

  await fireEvent(screen.getByTestId('dogs-list'), 'endReached');

  expect(paged).toHaveBeenCalledTimes(1);
});

test('a status filter starts again from page 1 with only its dogs', async () => {
  paged
    .mockResolvedValueOnce(page(range(1, 3), 1, 5, 3))
    .mockResolvedValueOnce(page(range(4, 2), 2, 5, 3))
    .mockResolvedValueOnce(page([dog(99, { name: 'Toby', status: 'Medical' })], 1, 1));
  await openDogs();
  await screen.findByText('Perro 1');
  await fireEvent(screen.getByTestId('dogs-list'), 'endReached');
  await screen.findByText('Perro 5');

  await fireEvent.press(screen.getByRole('radio', { name: 'Médico' }));

  await screen.findByText('Toby');
  expect(paged).toHaveBeenLastCalledWith(undefined, 'Medical', 1);
  expect(screen.queryByText('Perro 1')).not.toBeOnTheScreen();
  expect(screen.getByRole('radio', { name: 'Médico' })).toBeChecked();
  expect(screen.getByRole('radio', { name: 'Todos' })).not.toBeChecked();
});

test('Todos clears the status filter', async () => {
  paged.mockResolvedValue(page([dog(1)], 1, 1));
  await openDogs();
  await screen.findByText('Perro 1');
  await fireEvent.press(screen.getByRole('radio', { name: 'Médico' }));

  await fireEvent.press(screen.getByRole('radio', { name: 'Todos' }));

  expect(paged).toHaveBeenLastCalledWith(undefined, undefined, 1);
});

test('a search starts again from page 1', async () => {
  paged.mockResolvedValue(page([dog(1)], 1, 1));
  await openDogs();
  await screen.findByText('Perro 1');

  await fireEvent.changeText(screen.getByLabelText('Buscar perros'), 'luna');
  await fireEvent(screen.getByLabelText('Buscar perros'), 'submitEditing');

  expect(paged).toHaveBeenLastCalledWith('luna', undefined, 1);
});

test('a load failure shows the web message', async () => {
  paged.mockRejectedValue(new Error('down'));

  await openDogs();

  await screen.findByText('Error al cargar los perros.');
});

test('a 401 while loading sends the user to the login screen', async () => {
  paged.mockRejectedValue(new ApiError(401, 'unauthorized'));

  await openDogs();

  await screen.findByText('Iniciar sesión');
});

test('tapping a dog opens its detail', async () => {
  paged.mockResolvedValue(page([dog(7, { name: 'Rex' })], 1, 1));
  (dogsApi.get as jest.Mock).mockResolvedValue(dog(7, { name: 'Rex' }));
  (dogsApi.getPhotos as jest.Mock).mockResolvedValue([]);
  await openDogs();

  await fireEvent.press(await screen.findByText('Rex'));

  expect(screen).toHavePathname('/dogs/7');
});

test('Registrar Perro opens the check in form', async () => {
  paged.mockResolvedValue(page([], 1, 0));
  await openDogs();

  await fireEvent.press(await screen.findByRole('button', { name: 'Registrar Perro' }));

  expect(screen).toHavePathname('/dogs/new');
});
