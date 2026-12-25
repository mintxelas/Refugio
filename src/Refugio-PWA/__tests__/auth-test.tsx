import { act, fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { Text } from 'react-native';
import { useAuth } from '@/auth/auth-context';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import type { AuthUser } from '@shared/types';

jest.mock('@shared/api/auth', () => ({
  authApi: { me: jest.fn(), login: jest.fn(), logout: jest.fn() },
}));

const me = authApi.me as jest.Mock;
const login = authApi.login as jest.Mock;
const elena: AuthUser = { id: 1, name: 'Elena', email: 'elena@havensanctuary.org', role: 'Manager' } as AuthUser;

// Only these mocks: jest.resetAllMocks would also wipe the jest-expo setup mocks the router renders with.
beforeEach(() => [me, login, authApi.logout as jest.Mock].forEach(mock => mock.mockReset()));

async function submitLogin(email: string, password: string) {
  await fireEvent.changeText(await screen.findByLabelText('Correo electrónico'), email);
  await fireEvent.changeText(screen.getByLabelText('Contraseña'), password);
  await fireEvent.press(screen.getByText('Entrar'));
}

test('an anonymous user sees only the login screen', async () => {
  me.mockRejectedValue(new ApiError(401, 'unauthorized'));

  await renderRouter('./src/app', { initialUrl: '/' });

  await screen.findByText('Iniciar sesión');
  expect(screen).toHavePathname('/login');
});

test('a user with a session opens on Inicio', async () => {
  me.mockResolvedValue(elena);

  await renderRouter('./src/app');

  await screen.findByLabelText(/^Inicio, tab/);
  expect(screen).toHavePathname('/');
});

test('a 401 from any call sends the user to the login screen', async () => {
  me.mockResolvedValue(elena);
  let expire = () => {};
  function ExpiringHome() {
    expire = useAuth().expire;
    return <Text>Expiring home</Text>;
  }
  await renderRouter(
    { appDir: './src/app', overrides: { '(app)/(tabs)/index': ExpiringHome } },
    { initialUrl: '/' });
  await screen.findByText('Expiring home');

  await act(() => expire());

  await screen.findByText('Iniciar sesión');
});

test('valid credentials open Inicio', async () => {
  me.mockRejectedValue(new ApiError(401, 'unauthorized'));
  login.mockResolvedValue(elena);
  await renderRouter('./src/app');

  await submitLogin('elena@havensanctuary.org', 'shelter123');

  await screen.findByLabelText(/^Inicio, tab/);
  expect(login).toHaveBeenCalledWith('elena@havensanctuary.org', 'shelter123');
});

test('wrong credentials show the web message', async () => {
  me.mockRejectedValue(new ApiError(401, 'unauthorized'));
  login.mockRejectedValue(new ApiError(401, 'unauthorized'));
  await renderRouter('./src/app');

  await submitLogin('elena@havensanctuary.org', 'wrong');

  await screen.findByText('Email o contraseña incorrectos.');
});
