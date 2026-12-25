import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { Alert, Linking } from 'react-native';
import { adoptionsApi } from '@shared/api/adoptions';
import { authApi } from '@shared/api/auth';
import { ApiError } from '@shared/api/client';
import { adoption } from '@/test-utils/adoptions';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/adoptions', () => ({
  adoptionsApi: { list: jest.fn(), advance: jest.fn(), updateStatus: jest.fn(), get: jest.fn() },
}));

const api = adoptionsApi as unknown as Record<keyof typeof adoptionsApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
});

async function openAdoptions() {
  await renderRouter('./src/app', { initialUrl: '/adoptions' });
  await screen.findByRole('radio', { name: /^Solicitada/ });
}

const stage = (name: string) => screen.getByRole('radio', { name: new RegExp(`^${name}`) });

test('each stage chip shows its count and Rechazada only when there is one', async () => {
  api.list.mockResolvedValue([adoption(1), adoption(2), adoption(3, { status: 'Interview' })]);

  await openAdoptions();

  expect(stage('Solicitada')).toHaveAccessibleName('Solicitada (2)');
  expect(stage('Entrevista')).toHaveAccessibleName('Entrevista (1)');
  expect(stage('Visita domiciliaria')).toHaveAccessibleName('Visita domiciliaria (0)');
  expect(stage('Aprobada')).toHaveAccessibleName('Aprobada (0)');
  expect(stage('Finalizada')).toHaveAccessibleName('Finalizada (0)');
  expect(screen.queryByRole('radio', { name: /^Rechazada/ })).not.toBeOnTheScreen();
});

test('the first stage is selected and choosing another lists its cards', async () => {
  api.list.mockResolvedValue([
    adoption(1, { applicantName: 'Ana' }),
    adoption(2, { applicantName: 'Juan', status: 'Interview', type: 'Foster' }),
  ]);
  await openAdoptions();

  expect(stage('Solicitada')).toBeChecked();
  expect(screen.getByText('Ana')).toBeOnTheScreen();
  expect(screen.getByText('Adopción')).toBeOnTheScreen();
  expect(screen.getByText('Rex')).toBeOnTheScreen();
  expect(screen.getByText('3/11/2026')).toBeOnTheScreen();
  expect(screen.queryByText('Juan')).not.toBeOnTheScreen();

  await fireEvent.press(stage('Entrevista'));

  expect(screen.getByText('Juan')).toBeOnTheScreen();
  expect(screen.getByText('Acogida')).toBeOnTheScreen();
  expect(screen.queryByText('Ana')).not.toBeOnTheScreen();
});

test('a stage shows five cards and Ver más shows five more', async () => {
  api.list.mockResolvedValue(Array.from({ length: 7 }, (_, i) => adoption(i + 1)));
  await openAdoptions();

  expect(screen.getByText('Solicitante 5')).toBeOnTheScreen();
  expect(screen.queryByText('Solicitante 6')).not.toBeOnTheScreen();

  await fireEvent.press(screen.getByRole('button', { name: 'Ver más (2 más)' }));

  expect(screen.getByText('Solicitante 7')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: /^Ver más/ })).not.toBeOnTheScreen();
});

test('Avanzar moves the card to the stage the server answers', async () => {
  api.list.mockResolvedValue([adoption(1, { applicantName: 'Ana' })]);
  api.advance.mockResolvedValue(adoption(1, { applicantName: 'Ana', status: 'Interview' }));
  await openAdoptions();

  await fireEvent.press(screen.getByRole('button', { name: 'Avanzar' }));

  expect(api.advance).toHaveBeenCalledWith(1);
  expect(stage('Solicitada')).toHaveAccessibleName('Solicitada (0)');
  expect(stage('Entrevista')).toHaveAccessibleName('Entrevista (1)');
  expect(screen.queryByText('Ana')).not.toBeOnTheScreen();
});

test('Rechazar asks, then rejects and opens the Rechazada stage chip', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.list.mockResolvedValue([adoption(1)]);
  api.updateStatus.mockResolvedValue(adoption(1, { status: 'Rejected' }));
  await openAdoptions();

  await fireEvent.press(screen.getByRole('button', { name: 'Rechazar' }));

  expect(alert.mock.calls[0][0]).toBe('¿Rechazar esta adopción?');
  expect(api.updateStatus).toHaveBeenCalledWith(1, 'Rejected');
  expect(stage('Rechazada')).toHaveAccessibleName('Rechazada (1)');
});

test('cancelling Rechazar changes nothing', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![0].onPress!());
  api.list.mockResolvedValue([adoption(1)]);
  await openAdoptions();

  await fireEvent.press(screen.getByRole('button', { name: 'Rechazar' }));

  expect(api.updateStatus).not.toHaveBeenCalled();
});

test('a refused action shows the web message', async () => {
  api.list.mockResolvedValue([adoption(1)]);
  api.advance.mockRejectedValue(new ApiError(403, ''));
  await openAdoptions();

  await fireEvent.press(screen.getByRole('button', { name: 'Avanzar' }));

  expect(await screen.findByText('No tienes permiso para esta acción.')).toBeOnTheScreen();
});

test('a finalized card has no actions and a rejected one neither', async () => {
  api.list.mockResolvedValue([adoption(1, { status: 'Finalized' }), adoption(2, { status: 'Rejected' })]);
  await openAdoptions();

  await fireEvent.press(stage('Finalizada'));
  expect(screen.getByText('Solicitante 1')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Avanzar' })).not.toBeOnTheScreen();

  await fireEvent.press(stage('Rechazada'));
  expect(screen.getByText('Solicitante 2')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Avanzar' })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Rechazar' })).not.toBeOnTheScreen();
});

test('a volunteer sees the cards without actions', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.list.mockResolvedValue([adoption(1)]);

  await openAdoptions();

  expect(screen.getByText('Solicitante 1')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Avanzar' })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Rechazar' })).not.toBeOnTheScreen();
});

test('a card opens the adoption', async () => {
  api.list.mockResolvedValue([adoption(4, { applicantName: 'Ana' })]);
  api.get.mockResolvedValue(adoption(4, { applicantName: 'Ana' }));
  await openAdoptions();

  await fireEvent.press(screen.getByRole('link', { name: 'Ana' }));

  expect(screen).toHavePathname('/adoptions/4');
});

test('a failed load shows the error', async () => {
  api.list.mockRejectedValue(new Error('down'));

  await renderRouter('./src/app', { initialUrl: '/adoptions' });

  expect(await screen.findByText('Error al cargar las adopciones.')).toBeOnTheScreen();
  await waitFor(() => expect(api.list).toHaveBeenCalledTimes(1));
});

test('a Manager downloads the adoptions CSV from the export endpoint', async () => {
  const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(undefined);
  api.list.mockResolvedValue([]);
  await openAdoptions();

  await fireEvent.press(screen.getByRole('button', { name: 'Descargar CSV' }));

  expect(open).toHaveBeenCalledWith('/api/export/adoptions');
});

test('a volunteer has no CSV download', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.list.mockResolvedValue([]);

  await openAdoptions();

  expect(screen.queryByRole('button', { name: 'Descargar CSV' })).not.toBeOnTheScreen();
});
