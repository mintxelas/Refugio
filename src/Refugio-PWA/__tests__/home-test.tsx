import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { dashboardApi } from '@shared/api/dashboard';
import { dogsApi } from '@shared/api/dogs';
import { tasksApi } from '@shared/api/tasks';
import { formatEuro } from '@shared/format';
import { dog, range } from '@/test-utils/dogs';
import { stats, task } from '@/test-utils/home';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dashboard', () => ({ dashboardApi: { getStats: jest.fn(), getUrgentMedications: jest.fn() } }));
jest.mock('@shared/api/tasks', () => ({ tasksApi: { list: jest.fn(), complete: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({ dogsApi: { list: jest.fn(), paged: jest.fn(), get: jest.fn(), getPhotos: jest.fn().mockResolvedValue([]) } }));

const getStats = dashboardApi.getStats as jest.Mock;
const listTasks = tasksApi.list as jest.Mock;
const complete = tasksApi.complete as jest.Mock;
const listDogs = dogsApi.list as jest.Mock;

beforeEach(() => {
  [getStats, listTasks, complete, listDogs, dashboardApi.getUrgentMedications as jest.Mock, dogsApi.paged as jest.Mock]
    .forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  getStats.mockResolvedValue(stats());
  listTasks.mockResolvedValue([task(1, { title: 'Limpiar caniles', dueDateTime: '2026-12-28T10:00:00' }), task(2, { title: 'Comprar pienso' })]);
  listDogs.mockResolvedValue([dog(7, { name: 'Rex', breed: 'Galgo' })]);
});

const openHome = () => renderRouter('./src/app', { initialUrl: '/' });

test('shows the greeting, the date and the four figures', async () => {
  await openHome();

  expect(await screen.findByText('¡Buenos días!')).toBeOnTheScreen();
  const today = new Date().toLocaleDateString('es-ES', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' });
  expect(screen.getByText(today)).toBeOnTheScreen();
  expect(screen.getByText('Gestionando 23 perros')).toBeOnTheScreen();
  expect(screen.getByRole('link', { name: 'Total perros: 23' })).toBeOnTheScreen();
  expect(screen.getByRole('link', { name: 'Nuevas adopciones: 2' })).toBeOnTheScreen();
  expect(screen.getByRole('link', { name: 'Meds urgentes: 3' })).toBeOnTheScreen();
  expect(screen.getByText(formatEuro(400))).toBeOnTheScreen();
  expect(screen.getByText(`40% de ${formatEuro(1000)}`)).toBeOnTheScreen();
});

test.each([
  ['Total perros: 23', '/dogs'],
  ['Nuevas adopciones: 2', '/adoptions'],
  ['Meds urgentes: 3', '/health/urgent-medications'],
])('%s opens %s', async (label, path) => {
  (dogsApi.paged as jest.Mock).mockResolvedValue({ items: [], pageNumber: 1, totalCount: 0, pageSize: 20 });
  (dashboardApi.getUrgentMedications as jest.Mock).mockResolvedValue([]);
  await openHome();

  await fireEvent.press(await screen.findByRole('link', { name: label }));

  await waitFor(() => expect(screen).toHavePathname(path));
});

test('lists the first five pending tasks', async () => {
  listTasks.mockResolvedValue(Array.from({ length: 7 }, (_, i) => task(i + 1)));
  await openHome();

  expect(await screen.findByText('5 pendientes')).toBeOnTheScreen();
  expect(listTasks).toHaveBeenCalledWith(false);
  expect(screen.getByText('Tarea 5')).toBeOnTheScreen();
  expect(screen.queryByText('Tarea 6')).toBeNull();
});

test('completing a task removes it', async () => {
  complete.mockResolvedValue(undefined);
  await openHome();

  await fireEvent.press(await screen.findByRole('button', { name: 'Marcar completada: Limpiar caniles' }));

  expect(complete).toHaveBeenCalledWith(1);
  await waitFor(() => expect(screen.queryByText('Limpiar caniles')).toBeNull());
  expect(screen.getByText('1 pendientes')).toBeOnTheScreen();
});

test('a failed completion keeps the task and says why', async () => {
  complete.mockRejectedValue(new Error('down'));
  await openHome();

  await fireEvent.press(await screen.findByRole('button', { name: 'Marcar completada: Limpiar caniles' }));

  expect(await screen.findByText('Error al completar la acción.')).toBeOnTheScreen();
  expect(screen.getByText('Limpiar caniles')).toBeOnTheScreen();
});

test('no pending tasks says so', async () => {
  listTasks.mockResolvedValue([]);
  await openHome();

  expect(await screen.findByText('Sin tareas pendientes.')).toBeOnTheScreen();
});

test('shows up to six available dogs, each opening its page', async () => {
  listDogs.mockResolvedValue(range(1, 8));
  (dogsApi.get as jest.Mock).mockResolvedValue(dog(1));
  await openHome();

  expect(await screen.findByRole('link', { name: 'Perro 6' })).toBeOnTheScreen();
  expect(listDogs).toHaveBeenCalledWith(undefined, 'Available');
  expect(screen.queryByRole('link', { name: 'Perro 7' })).toBeNull();
  await fireEvent.press(screen.getByRole('link', { name: 'Perro 1' }));
  await waitFor(() => expect(screen).toHavePathname('/dogs/1'));
});

test('no available dogs says so; Ver todos opens Perros', async () => {
  listDogs.mockResolvedValue([]);
  (dogsApi.paged as jest.Mock).mockResolvedValue({ items: [], pageNumber: 1, totalCount: 0, pageSize: 20 });
  await openHome();

  expect(await screen.findByText('No se encontraron perros.')).toBeOnTheScreen();
  await fireEvent.press(screen.getByRole('link', { name: 'Ver todos' }));
  await waitFor(() => expect(screen).toHavePathname('/dogs'));
});

test('a failed load shows the web message', async () => {
  getStats.mockRejectedValue(new Error('down'));
  await openHome();

  expect(await screen.findByText('Error al cargar el panel.')).toBeOnTheScreen();
});
