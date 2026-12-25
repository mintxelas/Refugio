import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import * as ImagePicker from 'expo-image-picker';
import { Alert } from 'react-native';
import { authApi } from '@shared/api/auth';
import { dogsApi } from '@shared/api/dogs';
import type { DogPhotoDto } from '@shared/types';
import { dog } from '@/test-utils/dogs';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/dogs', () => ({
  dogsApi: {
    get: jest.fn(), getPhotos: jest.fn(), update: jest.fn(), delete: jest.fn(), paged: jest.fn(),
    uploadPhotos: jest.fn(), setDefaultPhoto: jest.fn(), deletePhoto: jest.fn(),
  },
}));
jest.mock('expo-image-picker', () => ({ launchCameraAsync: jest.fn(), launchImageLibraryAsync: jest.fn() }));

const api = dogsApi as unknown as Record<keyof typeof dogsApi, jest.Mock>;
const camera = ImagePicker.launchCameraAsync as jest.Mock;
const library = ImagePicker.launchImageLibraryAsync as jest.Mock;

const photo = (id: number, isDefault = false): DogPhotoDto =>
  ({ id, dogId: 7, url: `/photos/dogs/7/${id}.jpg`, isDefault, uploadedAt: '2026-01-10T00:00:00' });
const rex = dog(7, { name: 'Rex', breed: 'Pastor', ageMonths: 30, gender: 'Male', status: 'Available', weightKg: 28, arrivalDate: '2026-01-10T00:00:00' });
const asset = (name: string) => ({ uri: `blob:${name}`, fileName: name, mimeType: 'image/jpeg', file: { name } });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  [camera, library].forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.get.mockResolvedValue(rex);
  api.getPhotos.mockResolvedValue([photo(1, true), photo(2)]);
});

async function openEdit() {
  await renderRouter('./src/app', { initialUrl: '/dogs/7/edit' });
  await screen.findByDisplayValue('Rex');
}

const press = (name: string) => fireEvent.press(screen.getByRole('button', { name }));
const acceptConfirm = () => jest.spyOn(Alert, 'alert').mockImplementation((_t, _m, buttons) => buttons?.[1].onPress?.());
const uploadedPhotos = () => (api.uploadPhotos.mock.calls[0][1] as FormData).getAll('Photos');

test('the form opens with the dog and saves its changes', async () => {
  api.update.mockResolvedValue(rex);
  await openEdit();
  await fireEvent.changeText(screen.getByLabelText('Peso (kg)'), '30,5');
  await fireEvent.press(screen.getByRole('radio', { name: 'Médico' }));

  await press('Guardar cambios');

  expect(api.update).toHaveBeenCalledWith(7, {
    name: 'Rex', breed: 'Pastor', ageMonths: 30, gender: 'Male', status: 'Medical', weightKg: 30.5,
    traits: null, notes: null, arrivalDate: '2026-01-10',
  });
  await waitFor(() => expect(screen).toHavePathname('/dogs/7'));
});

test('back on the detail after saving, the dog shows its new values', async () => {
  api.update.mockResolvedValue(rex);
  await renderRouter('./src/app', { initialUrl: '/dogs/7' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Editar' }));
  await fireEvent.changeText(await screen.findByLabelText('Peso (kg)'), '30');
  api.get.mockResolvedValue({ ...rex, weightKg: 30 });

  await press('Guardar cambios');

  await screen.findByText('30kg');
  expect(screen).toHavePathname('/dogs/7');
});

test('a failed save shows the web message', async () => {
  api.update.mockRejectedValue(new Error('down'));
  await openEdit();

  await press('Guardar cambios');

  await screen.findByText('Error al guardar los cambios.');
});

test('a failed load shows the web message', async () => {
  api.get.mockRejectedValue(new Error('down'));

  await renderRouter('./src/app', { initialUrl: '/dogs/7/edit' });

  await screen.findByText('Error al cargar el perro.');
});

test('Hacer foto uploads the camera picture and shows it', async () => {
  camera.mockResolvedValue({ canceled: false, assets: [asset('a.jpg')] });
  api.uploadPhotos.mockResolvedValue({ urls: ['/photos/dogs/7/3.jpg'] });
  await openEdit();
  api.getPhotos.mockResolvedValue([photo(1, true), photo(2), photo(3)]);

  await press('Hacer foto');

  await waitFor(() => expect(screen.getAllByLabelText(/^Foto/)).toHaveLength(3));
  expect(api.uploadPhotos).toHaveBeenCalledWith(7, expect.any(FormData));
  expect(uploadedPhotos()).toHaveLength(1);
});

test('Elegir de la galería uploads every picture chosen', async () => {
  library.mockResolvedValue({ canceled: false, assets: [asset('a.jpg'), asset('b.jpg')] });
  api.uploadPhotos.mockResolvedValue({ urls: [] });
  await openEdit();

  await press('Elegir de la galería');

  await waitFor(() => expect(api.uploadPhotos).toHaveBeenCalled());
  expect(library).toHaveBeenCalledWith(expect.objectContaining({ allowsMultipleSelection: true, mediaTypes: ['images'] }));
  expect(uploadedPhotos()).toHaveLength(2);
});

test('cancelling the camera uploads nothing', async () => {
  camera.mockResolvedValue({ canceled: true, assets: null });
  await openEdit();

  await press('Hacer foto');

  await waitFor(() => expect(camera).toHaveBeenCalled());
  expect(api.uploadPhotos).not.toHaveBeenCalled();
});

test('a failed upload shows the web message', async () => {
  camera.mockResolvedValue({ canceled: false, assets: [asset('a.jpg')] });
  api.uploadPhotos.mockRejectedValue(new Error('too big'));
  await openEdit();

  await press('Hacer foto');

  await screen.findByText('Error al subir las fotos.');
});

test('another photo can become the default', async () => {
  api.setDefaultPhoto.mockResolvedValue(undefined);
  await openEdit();

  await press('Hacer predeterminada');

  expect(api.setDefaultPhoto).toHaveBeenCalledWith(2);
  expect(screen.getAllByLabelText('Foto predeterminada')).toHaveLength(1);
  expect(screen.getAllByRole('button', { name: 'Hacer predeterminada' })).toHaveLength(1);
});

test('a Manager removes a photo after confirming', async () => {
  acceptConfirm();
  api.deletePhoto.mockResolvedValue(undefined);
  await openEdit();

  await fireEvent.press(screen.getAllByRole('button', { name: 'Eliminar foto' })[1]);

  expect(Alert.alert).toHaveBeenCalledWith('¿Eliminar esta foto?', undefined, expect.any(Array));
  expect(api.deletePhoto).toHaveBeenCalledWith(2);
  await waitFor(() => expect(screen.getAllByLabelText(/^Foto/)).toHaveLength(1));
});

test('a Manager deletes the dog after confirming', async () => {
  acceptConfirm();
  api.delete.mockResolvedValue(undefined);
  api.paged.mockResolvedValue({ items: [], totalCount: 0, pageNumber: 1, pageSize: 20 });
  await openEdit();

  await press('Eliminar');

  expect(Alert.alert).toHaveBeenCalledWith('¿Eliminar a Rex? Puede deshacerse desde Admin.', undefined, expect.any(Array));
  expect(api.delete).toHaveBeenCalledWith(7);
  await waitFor(() => expect(screen).toHavePathname('/dogs'));
});

test('a Volunteer cannot remove photos or delete the dog', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);

  await openEdit();

  expect(screen.queryByRole('button', { name: 'Eliminar foto' })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Eliminar' })).not.toBeOnTheScreen();
  expect(screen.getByRole('button', { name: 'Hacer predeterminada' })).toBeOnTheScreen();
});
