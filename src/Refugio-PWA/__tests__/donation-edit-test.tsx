import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { authApi } from '@shared/api/auth';
import { financeApi } from '@shared/api/finance';
import { localDate } from '@shared/dates';
import { page } from '@/test-utils/dogs';
import { donation } from '@/test-utils/funds';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/finance', () => ({
  financeApi: { getDonationsPaged: jest.fn(), getDonation: jest.fn(), createDonation: jest.fn(), updateDonation: jest.fn() },
}));

const api = financeApi as unknown as Record<keyof typeof financeApi, jest.Mock>;
const ana = donation(3, { donorName: 'Ana', amount: 50, category: 'Monthly', notes: 'Cada mes', taxId: '12345678Z', date: '2026-11-03T00:00:00' });

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.getDonationsPaged.mockResolvedValue(page([ana], 1, 1, 25));
  api.getDonation.mockResolvedValue(ana);
});

async function openFunds() {
  await renderRouter('./src/app', { initialUrl: '/funds' });
  await screen.findByText('Ana');
}

test('a new donation starts today as Única vez and saves back to the list', async () => {
  api.createDonation.mockResolvedValue(donation(9));
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  await openFunds();

  await fireEvent.press(screen.getByRole('button', { name: 'Añadir' }));
  expect(await screen.findByLabelText('Fecha')).toHaveDisplayValue(localDate(new Date()));
  expect(screen.getByRole('radio', { name: 'Única vez' })).toBeChecked();
  await fireEvent.changeText(screen.getByLabelText('Nombre del donante'), ' Luis ');
  await fireEvent.changeText(screen.getByLabelText('Importe'), '12,5');
  await fireEvent.press(screen.getByRole('radio', { name: 'Empresa' }));
  await fireEvent.changeText(screen.getByLabelText('NIF / CIF'), ' B12345678 ');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.createDonation).toHaveBeenCalledWith({
    donorName: 'Luis', amount: 12.5, category: 'Corporate', notes: null, taxId: 'B12345678', date: localDate(new Date()),
  });
  await waitFor(() => expect(screen).toHavePathname('/funds'));
  expect(api.getDonationsPaged).toHaveBeenCalledTimes(2);
});

test('a donation needs a donor and an amount over 0', async () => {
  await openFunds();
  await fireEvent.press(screen.getByRole('button', { name: 'Añadir' }));

  await fireEvent.changeText(await screen.findByLabelText('Importe'), '0');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(screen.getByText('El nombre del donante es obligatorio.')).toBeOnTheScreen();
  expect(screen.getByText('El importe debe ser mayor que 0.')).toBeOnTheScreen();
  expect(api.createDonation).not.toHaveBeenCalled();
});

test('a Manager edits a donation with its tax ID', async () => {
  api.updateDonation.mockResolvedValue(ana);
  await openFunds();

  await fireEvent.press(screen.getByRole('link', { name: 'Ana' }));
  expect(await screen.findByLabelText('Nombre del donante')).toHaveDisplayValue('Ana');
  expect(screen.getByLabelText('Importe')).toHaveDisplayValue('50');
  expect(screen.getByRole('radio', { name: 'Mensual' })).toBeChecked();
  expect(screen.getByLabelText('Fecha')).toHaveDisplayValue('2026-11-03');
  expect(screen.getByLabelText('NIF / CIF')).toHaveDisplayValue('12345678Z');
  await fireEvent.changeText(screen.getByLabelText('Notas'), '');
  await fireEvent.press(screen.getByRole('button', { name: 'Guardar' }));

  expect(api.updateDonation).toHaveBeenCalledWith(3, {
    donorName: 'Ana', amount: 50, category: 'Monthly', notes: null, taxId: '12345678Z', date: '2026-11-03',
  });
  await waitFor(() => expect(screen).toHavePathname('/funds'));
});

test('a volunteer edits a donation without its tax ID, which the API withholds', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  await openFunds();

  await fireEvent.press(screen.getByRole('link', { name: 'Ana' }));
  await screen.findByLabelText('Nombre del donante');

  expect(screen.queryByLabelText('NIF / CIF')).not.toBeOnTheScreen();
});

test('a missing donation shows the web message', async () => {
  api.getDonation.mockRejectedValue(new Error('404'));

  await renderRouter('./src/app', { initialUrl: '/funds/donations/3' });

  expect(await screen.findByText('Donación no encontrada.')).toBeOnTheScreen();
});

test('a failed save shows the error', async () => {
  api.updateDonation.mockRejectedValue(new Error('down'));
  await renderRouter('./src/app', { initialUrl: '/funds/donations/3' });

  await fireEvent.press(await screen.findByRole('button', { name: 'Guardar' }));

  expect(await screen.findByText('Error al guardar.')).toBeOnTheScreen();
});
