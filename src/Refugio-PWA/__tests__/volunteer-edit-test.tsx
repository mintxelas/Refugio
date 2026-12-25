import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { Alert } from 'react-native';
import { authApi } from '@shared/api/auth';
import { volunteersApi } from '@shared/api/volunteers';
import { page } from '@/test-utils/dogs';
import { manager } from '@/test-utils/users';
import { volunteerRow } from '@/test-utils/volunteers';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/volunteers', () => ({
  volunteersApi: { paged: jest.fn(), counts: jest.fn(), get: jest.fn(), create: jest.fn(), update: jest.fn(), delete: jest.fn() },
}));

const api = volunteersApi as unknown as Record<keyof typeof volunteersApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');
const marta = volunteerRow(3, {
  name: 'Marta', email: 'marta@example.org', phone: '600123123', role: 'Manager', status: 'Pending',
  notes: 'Fines de semana', canLogin: true, preferredLanguage: 'es',
});

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.counts.mockResolvedValue({ total: 1, active: 0, pending: 1 });
  api.paged.mockResolvedValue(page([marta], 1, 1, 25));
  api.get.mockResolvedValue(marta);
});

test('a new volunteer has no status; a login asks for a password', async () => {
  api.create.mockResolvedValue(volunteerRow(9));
  await renderRouter('./src/app', { initialUrl: '/volunteers/new' });

  await fireEvent.changeText(await screen.findByLabelText('Nombre'), ' Lucía ');
  await fireEvent.changeText(screen.getByLabelText('Email'), ' lucia@example.org ');
  await fireEvent.changeText(screen.getByLabelText('Teléfono'), '611222333');
  expect(screen.queryByRole('radiogroup', { name: 'Estado' })).toBeNull();
  expect(screen.queryByLabelText('Contraseña')).toBeNull();
  await fireEvent(screen.getByLabelText('Puede iniciar sesión'), 'valueChange', true);
  await fireEvent.changeText(screen.getByLabelText('Contraseña'), 'secreto123');
  await fireEvent.press(screen.getByRole('radio', { name: 'Responsable' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.create).toHaveBeenCalledWith({
    name: 'Lucía', email: 'lucia@example.org', phone: '611222333', role: 'Manager', notes: null,
    canLogin: true, password: 'secreto123', preferredLanguage: null,
  });
  await waitFor(() => expect(screen).toHavePathname('/volunteers'));
});

test('a volunteer needs a name and an email', async () => {
  await renderRouter('./src/app', { initialUrl: '/volunteers/new' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El nombre es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('El email es obligatorio.')).toBeOnTheScreen();
  expect(api.create).not.toHaveBeenCalled();
});

test('editing shows every field and keeps the password when left blank', async () => {
  api.update.mockResolvedValue(marta);
  await renderRouter('./src/app', { initialUrl: '/volunteers/3' });

  expect(await screen.findByLabelText('Nombre')).toHaveDisplayValue('Marta');
  expect(screen.getByLabelText('Email')).toHaveDisplayValue('marta@example.org');
  expect(screen.getByLabelText('Notas')).toHaveDisplayValue('Fines de semana');
  expect(screen.getByRole('radio', { name: 'Responsable' })).toBeChecked();
  expect(screen.getByRole('radio', { name: 'Pendiente' })).toBeChecked();
  expect(screen.getByLabelText('Nueva contraseña (dejar en blanco para mantener la actual)')).toHaveDisplayValue('');
  await fireEvent.press(screen.getByRole('radio', { name: 'Activo' }));
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.update).toHaveBeenCalledWith(3, {
    name: 'Marta', email: 'marta@example.org', phone: '600123123', role: 'Manager', notes: 'Fines de semana',
    canLogin: true, status: 'Active', newPassword: null, preferredLanguage: 'es',
  });
  await waitFor(() => expect(screen).toHavePathname('/volunteers'));
});

test('a failed save shows the error', async () => {
  api.update.mockRejectedValue(new Error('409'));
  await renderRouter('./src/app', { initialUrl: '/volunteers/3' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});

test('a missing volunteer shows the web message', async () => {
  api.get.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/volunteers/3' });

  expect(await screen.findByText('Voluntario no encontrado.')).toBeOnTheScreen();
});

test('deleting asks first, then returns to the list', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.delete.mockResolvedValue(undefined);
  await renderRouter('./src/app', { initialUrl: '/volunteers/3' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Eliminar' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar este voluntario?');
  expect(api.delete).toHaveBeenCalledWith(3);
  await waitFor(() => expect(screen).toHavePathname('/volunteers'));
});

test('a new volunteer has no Eliminar', async () => {
  await renderRouter('./src/app', { initialUrl: '/volunteers/new' });

  await screen.findByRole('button', { name: 'Guardar' });
  expect(screen.queryByRole('button', { name: 'Eliminar' })).toBeNull();
});
