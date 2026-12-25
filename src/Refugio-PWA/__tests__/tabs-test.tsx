import { fireEvent, renderRouter, screen } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import type { AuthUser } from '@shared/types';

jest.mock('@shared/api/auth', () => ({
  authApi: { me: jest.fn(), login: jest.fn(), logout: jest.fn() },
}));

const elena = { id: 1, name: 'Elena', email: 'elena@havensanctuary.org', role: 'Manager' } as AuthUser;

beforeEach(() => (authApi.me as jest.Mock).mockResolvedValue(elena));

const tabs: [string, string][] = [
  ['Perros', '/dogs'],
  ['Adopciones', '/adoptions'],
  ['Fondos', '/funds'],
  ['Más', '/more'],
  ['Inicio', '/'],
];

test('the bottom tabs are Inicio, Perros, Adopciones, Fondos and Más', async () => {
  await renderRouter('./src/app', { initialUrl: '/' });

  const buttons = await screen.findAllByLabelText(/, tab, \d of 5$/);
  expect(buttons.map(button => button.props.accessibilityLabel.split(',')[0]))
    .toEqual(['Inicio', 'Perros', 'Adopciones', 'Fondos', 'Más']);
});

test.each(tabs)('tapping %s opens %s', async (label, path) => {
  await renderRouter('./src/app', { initialUrl: '/dogs' });

  await fireEvent.press(await screen.findByLabelText(new RegExp(`^${label}, tab`)));

  expect(screen).toHavePathname(path);
});
