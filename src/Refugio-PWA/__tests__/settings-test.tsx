import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import * as ImagePicker from 'expo-image-picker';
import { Linking } from 'react-native';
import { authApi } from '@shared/api/auth';
import { settingsApi } from '@shared/api/settings';
import { manager } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/settings', () => ({ settingsApi: { get: jest.fn(), update: jest.fn(), uploadLogo: jest.fn() } }));
jest.mock('expo-image-picker', () => ({ launchCameraAsync: jest.fn(), launchImageLibraryAsync: jest.fn() }));

const api = settingsApi as unknown as Record<keyof typeof settingsApi, jest.Mock>;
const library = ImagePicker.launchImageLibraryAsync as jest.Mock;
const camera = ImagePicker.launchCameraAsync as jest.Mock;
const haven = { id: 1, name: 'Haven Sanctuary', phrase: 'Cada cola un hogar', logoUrl: null };

beforeEach(() => {
  [...Object.values(api), library, camera].forEach(m => m.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.get.mockResolvedValue(haven);
});

const openSettings = () => renderRouter('./src/app', { initialUrl: '/settings' });

test('saves the name and phrase, then says so', async () => {
  api.update.mockResolvedValue({ ...haven, name: 'Refugio Sur', phrase: null });
  await openSettings();

  expect(await screen.findByLabelText('Nombre del refugio')).toHaveDisplayValue('Haven Sanctuary');
  expect(screen.getByLabelText('Lema / Frase')).toHaveDisplayValue('Cada cola un hogar');
  await fireEvent.changeText(screen.getByLabelText('Nombre del refugio'), ' Refugio Sur ');
  await fireEvent.changeText(screen.getByLabelText('Lema / Frase'), ' ');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar configuración' }));

  expect(api.update).toHaveBeenCalledWith('Refugio Sur', null);
  expect(await screen.findByText('Configuración guardada correctamente.')).toBeOnTheScreen();
});

test('the name is required', async () => {
  await openSettings();
  await fireEvent.changeText(await screen.findByLabelText('Nombre del refugio'), ' ');

  await fireEvent.press(screen.getByRole('button', { name: 'Guardar configuración' }));

  expect(screen.getByText('El nombre del refugio es obligatorio.')).toBeOnTheScreen();
  expect(api.update).not.toHaveBeenCalled();
});

test('a failed save shows the web message', async () => {
  api.update.mockRejectedValue(new Error('down'));
  await openSettings();

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar configuración' }));

  expect(await screen.findByText('Error al guardar la configuración.')).toBeOnTheScreen();
});

test('a failed load shows the web message', async () => {
  api.get.mockRejectedValue(new Error('down'));
  await openSettings();

  expect(await screen.findByText('Error al cargar la configuración.')).toBeOnTheScreen();
});

test('a PNG from the gallery becomes the logo; the camera is not offered', async () => {
  const png = new File(['png'], 'logo.png', { type: 'image/png' });
  library.mockResolvedValue({ canceled: false, assets: [{ uri: 'blob:l', mimeType: 'image/png', file: png }] });
  api.uploadLogo.mockResolvedValue({ url: '/photos/logo.png' });
  await openSettings();
  expect(await screen.findByText('Logotipo del refugio')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Hacer foto' })).toBeNull();

  await fireEvent.press(screen.getByRole('button', { name: 'Subir logotipo' }));

  expect(library).toHaveBeenCalledWith(expect.objectContaining({ mediaTypes: ['images'], allowsMultipleSelection: false }));
  const form = api.uploadLogo.mock.calls[0][0] as FormData;
  expect(form.get('Logo')).toBe(png);
  expect(await screen.findByLabelText('logo')).toHaveProp('source', { uri: '/photos/logo.png' });
  expect(camera).not.toHaveBeenCalled();
});

test('a picture that is not a PNG is refused before uploading', async () => {
  library.mockResolvedValue({ canceled: false, assets: [{ uri: 'blob:j', mimeType: 'image/jpeg', file: { name: 'foto.jpg' } }] });
  await openSettings();

  await fireEvent.press(await screen.findByRole('button', { name: 'Subir logotipo' }));

  expect(await screen.findByText('Error al subir el logotipo. Solo PNG, máximo 5 MB.')).toBeOnTheScreen();
  expect(api.uploadLogo).not.toHaveBeenCalled();
});

test('a refused upload shows the web message', async () => {
  library.mockResolvedValue({ canceled: false, assets: [{ uri: 'blob:l', mimeType: 'image/png', file: { name: 'grande.png' } }] });
  api.uploadLogo.mockRejectedValue(new Error('413'));
  await openSettings();

  await fireEvent.press(await screen.findByRole('button', { name: 'Subir logotipo' }));

  expect(await screen.findByText('Error al subir el logotipo. Solo PNG, máximo 5 MB.')).toBeOnTheScreen();
});

test('cancelling the gallery changes nothing', async () => {
  library.mockResolvedValue({ canceled: true, assets: null });
  await openSettings();

  await fireEvent.press(await screen.findByRole('button', { name: 'Subir logotipo' }));

  await waitFor(() => expect(library).toHaveBeenCalled());
  expect(api.uploadLogo).not.toHaveBeenCalled();
});

test('the backup downloads from the web endpoint', async () => {
  const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(undefined);
  await openSettings();

  await fireEvent.press(await screen.findByRole('button', { name: 'Descargar copia de seguridad' }));

  expect(open).toHaveBeenCalledWith('/api/settings/backup');
});
