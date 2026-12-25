import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import * as ImagePicker from 'expo-image-picker';
import { Alert } from 'react-native';
import { authApi } from '@shared/api/auth';
import { financeApi } from '@shared/api/finance';
import { localDate } from '@shared/dates';
import { formatEuro } from '@shared/format';
import type { ExpensePhotoDto } from '@shared/types';
import { page } from '@/test-utils/dogs';
import { expense } from '@/test-utils/funds';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/finance', () => ({
  financeApi: {
    getExpensesPaged: jest.fn(), getExpense: jest.fn(), getExpensePhotos: jest.fn(), createExpense: jest.fn(),
    updateExpense: jest.fn(), uploadExpensePhotos: jest.fn(), deleteExpensePhoto: jest.fn(),
  },
}));
jest.mock('expo-image-picker', () => ({ launchCameraAsync: jest.fn(), launchImageLibraryAsync: jest.fn() }));

const api = financeApi as unknown as Record<keyof typeof financeApi, jest.Mock>;
const camera = ImagePicker.launchCameraAsync as jest.Mock;
const library = ImagePicker.launchImageLibraryAsync as jest.Mock;
const alert = jest.spyOn(Alert, 'alert');
const feed = expense(6, {
  description: 'Pienso', amount: 131, category: 'Food', notes: 'Saco grande', date: '2026-11-04T00:00:00',
  taxLines: [{ ivaRate: 21, taxBase: 100, ivaAmount: 21 }, { ivaRate: 10, taxBase: 10, ivaAmount: 0 }],
});
const receipt = (id: number): ExpensePhotoDto => ({ id, expenseId: 6, url: `/photos/expenses/6/${id}.jpg`, uploadedAt: '2026-11-04T00:00:00' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  [camera, library, alert].forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.getExpensesPaged.mockResolvedValue(page([], 1, 0, 25));
  api.getExpense.mockResolvedValue(feed);
  api.getExpensePhotos.mockResolvedValue([receipt(1)]);
});

async function openNew() {
  await renderRouter('./src/app', { initialUrl: '/funds?tab=expenses' });
  await fireEvent.press(await screen.findByRole('button', { name: 'Añadir' }));
  await screen.findByLabelText('Descripción');
}

const openFeed = async () => {
  await renderRouter('./src/app', { initialUrl: '/funds/expenses/6' });
  await screen.findByDisplayValue('Pienso');
};

const typeLine = async (line: number, rate: string, base: string, iva: string) => {
  await fireEvent.changeText(screen.getByLabelText(`IVA % línea ${line}`), rate);
  await fireEvent.changeText(screen.getByLabelText(`Base línea ${line}`), base);
  await fireEvent.changeText(screen.getByLabelText(`Importe IVA línea ${line}`), iva);
};

test('a new expense starts today as Otro with one empty tax line and no receipts', async () => {
  await openNew();

  expect(screen.getByLabelText('Fecha')).toHaveDisplayValue(localDate(new Date()));
  expect(screen.getByRole('radio', { name: 'Otro' })).toBeChecked();
  expect(screen.getByLabelText('IVA % línea 1')).toHaveDisplayValue('');
  expect(screen.queryByLabelText('IVA % línea 2')).not.toBeOnTheScreen();
  expect(screen.queryByText('Justificantes')).not.toBeOnTheScreen();
});

test('saving a new expense sends its lines, decimal commas included, and returns to Gastos', async () => {
  api.createExpense.mockResolvedValue(expense(9));
  await openNew();

  await fireEvent.changeText(screen.getByLabelText('Descripción'), ' Vacunas ');
  await fireEvent.changeText(screen.getByLabelText('Importe'), '12,1');
  await fireEvent.press(screen.getByRole('radio', { name: 'Médico' }));
  await typeLine(1, '21', '10', '2,1');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.createExpense).toHaveBeenCalledWith({
    description: 'Vacunas', amount: 12.1, category: 'Medical', notes: null, date: localDate(new Date()),
    taxLines: [{ ivaRate: 21, taxBase: 10, ivaAmount: 2.1 }],
  });
  await waitFor(() => expect(screen).toHavePathname('/funds'));
  expect(screen.getByRole('tab', { name: 'Gastos' })).toBeSelected();
});

test('an expense needs a description, an amount and complete lines', async () => {
  await openNew();

  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('La descripción es obligatoria.')).toBeOnTheScreen();
  expect(screen.getByText('El importe debe ser mayor que 0.')).toBeOnTheScreen();
  expect(screen.getByText('Corrige los errores de las líneas de IVA antes de guardar.')).toBeOnTheScreen();
  expect(screen.getByText('Fila 1: Todos los campos son obligatorios.')).toBeOnTheScreen();
  expect(api.createExpense).not.toHaveBeenCalled();
});

test('a line says which IVA amount it should have', async () => {
  await openNew();

  await typeLine(1, '21', '100', '20');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('Fila 1: El importe debe ser 21% × Base = 21.00.')).toBeOnTheScreen();
});

test('the amount must equal the lines total', async () => {
  await openNew();

  await fireEvent.changeText(screen.getByLabelText('Descripción'), 'Pienso');
  await fireEvent.changeText(screen.getByLabelText('Importe'), '120');
  await typeLine(1, '21', '100', '21');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText(`El importe debe ser igual a la suma de base e IVA de las líneas: ${formatEuro(121)}.`)).toBeOnTheScreen();
  expect(api.createExpense).not.toHaveBeenCalled();
});

test('lines are added up to five and the last one cannot be removed', async () => {
  await openNew();

  expect(screen.getByRole('button', { name: 'Eliminar línea 1' })).toBeDisabled();
  for (let i = 0; i < 4; i++) await fireEvent.press(screen.getByRole('button', { name: 'Añadir línea' }));
  expect(screen.getByLabelText('IVA % línea 5')).toBeOnTheScreen();
  expect(screen.getByRole('button', { name: 'Añadir línea' })).toBeDisabled();

  await typeLine(2, '10', '5', '0,5');
  await fireEvent.press(screen.getByRole('button', { name: 'Eliminar línea 1' }));

  expect(screen.queryByLabelText('IVA % línea 5')).not.toBeOnTheScreen();
  expect(screen.getByLabelText('IVA % línea 1')).toHaveDisplayValue('10');
});

test('editing shows the expense with its lines and receipts, and saves it', async () => {
  api.updateExpense.mockResolvedValue(feed);
  await openFeed();

  expect(screen.getByLabelText('Importe')).toHaveDisplayValue('131');
  expect(screen.getByRole('radio', { name: 'Alimentación' })).toBeChecked();
  expect(screen.getByLabelText('Fecha')).toHaveDisplayValue('2026-11-04');
  expect(screen.getByLabelText('Notas')).toHaveDisplayValue('Saco grande');
  expect(screen.getByLabelText('Base línea 2')).toHaveDisplayValue('10');
  expect(screen.getByText('Justificantes')).toBeOnTheScreen();
  expect(screen.getAllByLabelText('Justificante')).toHaveLength(1);

  await typeLine(2, '10', '10', '1');
  await fireEvent.changeText(screen.getByLabelText('Importe'), '132');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.updateExpense).toHaveBeenCalledWith(6, {
    description: 'Pienso', amount: 132, category: 'Food', notes: 'Saco grande', date: '2026-11-04',
    taxLines: [{ ivaRate: 21, taxBase: 100, ivaAmount: 21 }, { ivaRate: 10, taxBase: 10, ivaAmount: 1 }],
  });
});

test('Hacer foto uploads the camera photo as a receipt', async () => {
  camera.mockResolvedValue({ canceled: false, assets: [{ uri: 'blob:r', fileName: 'r.jpg', mimeType: 'image/jpeg', file: { name: 'r.jpg' } }] });
  api.uploadExpensePhotos.mockResolvedValue({ urls: [] });
  await openFeed();
  api.getExpensePhotos.mockResolvedValue([receipt(1), receipt(2)]);

  await fireEvent.press(screen.getByRole('button', { name: 'Hacer foto' }));

  await waitFor(() => expect(screen.getAllByLabelText('Justificante')).toHaveLength(2));
  const [id, upload] = api.uploadExpensePhotos.mock.calls[0];
  expect(id).toBe(6);
  expect((upload as FormData).getAll('Photos')).toHaveLength(1);
});

test('cancelling the gallery uploads nothing', async () => {
  library.mockResolvedValue({ canceled: true, assets: null });
  await openFeed();

  await fireEvent.press(screen.getByRole('button', { name: 'Elegir de la galería' }));

  expect(library).toHaveBeenCalled();
  expect(api.uploadExpensePhotos).not.toHaveBeenCalled();
});

test('a failed upload shows the error', async () => {
  library.mockResolvedValue({ canceled: false, assets: [{ uri: 'blob:r', file: { name: 'r.jpg' } }] });
  api.uploadExpensePhotos.mockRejectedValue(new Error('down'));
  await openFeed();

  await fireEvent.press(screen.getByRole('button', { name: 'Elegir de la galería' }));

  expect(await screen.findByText('Error al subir las fotos.')).toBeOnTheScreen();
});

test('a Manager removes a receipt after confirming; a volunteer cannot', async () => {
  alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());
  api.deleteExpensePhoto.mockResolvedValue(undefined);
  await openFeed();

  await fireEvent.press(screen.getByRole('button', { name: 'Eliminar foto' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar esta foto?');
  expect(api.deleteExpensePhoto).toHaveBeenCalledWith(1);
  expect(screen.queryByLabelText('Justificante')).not.toBeOnTheScreen();
});

test('a volunteer sees the receipts without removing them', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);

  await openFeed();

  expect(screen.getByLabelText('Justificante')).toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Eliminar foto' })).not.toBeOnTheScreen();
});

test('a missing expense shows the web message', async () => {
  api.getExpense.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/funds/expenses/6' });

  expect(await screen.findByText('Gasto no encontrado.')).toBeOnTheScreen();
});
