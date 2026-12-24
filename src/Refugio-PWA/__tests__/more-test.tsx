import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import type { AuthUser } from '@shared/types';

jest.mock('@shared/api/auth', () => ({
  authApi: { me: jest.fn(), login: jest.fn(), logout: jest.fn() },
}));

const me = authApi.me as jest.Mock;
const manager = { id: 1, name: 'Elena', email: 'elena@havensanctuary.org', role: 'Manager' } as AuthUser;
const volunteer = { id: 2, name: 'Pablo', email: 'pablo@example.org', role: 'Volunteer' } as AuthUser;

const everyone = ['Salud', 'Calendario', 'Informes', 'Cambiar contraseña', 'Cerrar sesión'];
const managerOnly = ['Voluntarios', 'Eliminados', 'Ajustes'];

async function openMore(user: AuthUser) {
  me.mockResolvedValue(user);
  await renderRouter('./src/app', { initialUrl: '/more' });
  await screen.findByText('Cerrar sesión');
}

test('a Volunteer sees no Manager entries', async () => {
  await openMore(volunteer);

  for (const entry of everyone) expect(screen.getByText(entry)).toBeOnTheScreen();
  for (const entry of managerOnly) expect(screen.queryByText(entry)).not.toBeOnTheScreen();
});

test('a Manager sees every entry', async () => {
  await openMore(manager);

  for (const entry of [...everyone, ...managerOnly]) expect(screen.getByText(entry)).toBeOnTheScreen();
});

test.each([
  ['Salud', '/health'],
  ['Calendario', '/calendar'],
  ['Informes', '/reports'],
  ['Voluntarios', '/volunteers'],
  ['Eliminados', '/admin/deleted'],
  ['Ajustes', '/settings'],
  ['Cambiar contraseña', '/change-password'],
])('%s opens %s', async (entry, path) => {
  await openMore(manager);

  await fireEvent.press(screen.getByText(entry));

  expect(screen).toHavePathname(path);
});

test('Cerrar sesión ends the session and shows the login screen', async () => {
  (authApi.logout as jest.Mock).mockResolvedValue(undefined);
  await openMore(manager);

  await fireEvent.press(screen.getByText('Cerrar sesión'));

  await screen.findByText('Iniciar sesión');
  expect(authApi.logout).toHaveBeenCalled();
});
