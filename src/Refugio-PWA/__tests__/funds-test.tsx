import { fireEvent, renderRouter, screen, waitFor } from 'expo-router/testing-library';
import { Alert, Linking } from 'react-native';
import { authApi } from '@shared/api/auth';
import { financeApi } from '@shared/api/finance';
import { formatEuro } from '@shared/format';
import { page } from '@/test-utils/dogs';
import { donation, expense, goal } from '@/test-utils/funds';
import { manager, volunteer } from '@/test-utils/users';

jest.mock('@shared/api/auth', () => ({ authApi: { me: jest.fn() } }));
jest.mock('@shared/api/finance', () => ({
  financeApi: {
    getDonationsPaged: jest.fn(), getExpensesPaged: jest.fn(), getGoals: jest.fn(), getSummary: jest.fn(),
    deleteDonation: jest.fn(), deleteExpense: jest.fn(), deleteGoal: jest.fn(),
  },
}));

const api = financeApi as unknown as Record<keyof typeof financeApi, jest.Mock>;
const alert = jest.spyOn(Alert, 'alert');
const accept = () => alert.mockImplementation((_title, _message, buttons) => buttons![1].onPress!());

beforeEach(() => {
  Object.values(api).forEach(mock => mock.mockReset());
  alert.mockReset();
  (authApi.me as jest.Mock).mockResolvedValue(manager);
  api.getDonationsPaged.mockResolvedValue(page([], 1, 0, 25));
  api.getExpensesPaged.mockResolvedValue(page([], 1, 0, 25));
  api.getGoals.mockResolvedValue([]);
});

async function openFunds(url = '/funds') {
  await renderRouter('./src/app', { initialUrl: url });
  await screen.findByRole('tab', { name: 'Donaciones' });
}

const segment = (name: string) => screen.getByRole('tab', { name });

test('Donaciones is the first segment and lists each donation as the web table does', async () => {
  api.getDonationsPaged.mockResolvedValue(page([
    donation(1, { donorName: 'Ana', amount: 50, category: 'Monthly', notes: 'Cada mes' }),
  ], 1, 1, 25));

  await openFunds();

  expect(segment('Donaciones')).toBeSelected();
  expect(await screen.findByText('Ana')).toBeOnTheScreen();
  expect(screen.getByText('3/11/2026 · Mensual')).toBeOnTheScreen();
  expect(screen.getByText(formatEuro(50))).toBeOnTheScreen();
  expect(screen.getByText('Cada mes')).toBeOnTheScreen();
  expect(api.getDonationsPaged).toHaveBeenCalledWith(1);
});

test('reaching the end of the donations loads the next page', async () => {
  api.getDonationsPaged
    .mockResolvedValueOnce(page([donation(1), donation(2)], 1, 3, 2))
    .mockResolvedValueOnce(page([donation(3)], 2, 3, 2));
  await openFunds();
  await screen.findByText('Donante 2');

  await fireEvent(screen.getByTestId('funds-list'), 'endReached');

  expect(await screen.findByText('Donante 3')).toBeOnTheScreen();
  expect(api.getDonationsPaged).toHaveBeenLastCalledWith(2);
});

test('Gastos lists each expense', async () => {
  api.getExpensesPaged.mockResolvedValue(page([expense(4, { description: 'Pienso', amount: 121, category: 'Food' })], 1, 1, 25));
  await openFunds();

  await fireEvent.press(segment('Gastos'));

  expect(segment('Gastos')).toBeSelected();
  expect(await screen.findByText('Pienso')).toBeOnTheScreen();
  expect(screen.getByText('4/11/2026 · Alimentación')).toBeOnTheScreen();
  expect(screen.getByText(formatEuro(121))).toBeOnTheScreen();
});

test('Objetivos shows each goal with its progress', async () => {
  api.getGoals.mockResolvedValue([goal(5, { title: 'Furgoneta', description: 'Para traslados', deadline: '2027-03-01T00:00:00' })]);

  await openFunds('/funds?tab=goals');

  expect(segment('Objetivos')).toBeSelected();
  expect(await screen.findByText('Furgoneta')).toBeOnTheScreen();
  expect(screen.getByText('Para traslados')).toBeOnTheScreen();
  expect(screen.getByText(`${formatEuro(250)} recaudado`)).toBeOnTheScreen();
  expect(screen.getByText(`25% de ${formatEuro(1000)}`)).toBeOnTheScreen();
  expect(screen.getByText('Fecha límite: 1/3/2027')).toBeOnTheScreen();
});

test('Resumen shows the totals and each month of the current year', async () => {
  api.getSummary.mockResolvedValue({
    totalIncome: 300, totalExpenses: 120,
    monthly: [{ month: 1, income: 300, expenses: 100 }, { month: 2, income: 0, expenses: 20 }],
  });
  await openFunds();

  await fireEvent.press(segment('Resumen'));

  expect(api.getSummary).toHaveBeenCalledWith(new Date().getFullYear());
  expect(await screen.findByText(formatEuro(300))).toBeOnTheScreen();
  expect(screen.getByText('Total ingresos')).toBeOnTheScreen();
  expect(screen.getByText(formatEuro(120))).toBeOnTheScreen();
  expect(screen.getByText('enero')).toBeOnTheScreen();
  expect(screen.getByText(`Neto ${formatEuro(200)}`)).toBeOnTheScreen();
  expect(screen.getByText('febrero')).toBeOnTheScreen();
  expect(screen.getByText(`Neto ${formatEuro(-20)}`)).toBeOnTheScreen();
});

test('a Manager deletes a donation after confirming and the list reloads', async () => {
  accept();
  api.getDonationsPaged.mockResolvedValueOnce(page([donation(1)], 1, 1, 25)).mockResolvedValueOnce(page([], 1, 0, 25));
  api.deleteDonation.mockResolvedValue(undefined);
  await openFunds();
  await screen.findByText('Donante 1');

  await fireEvent.press(screen.getByRole('button', { name: 'Eliminar Donante 1' }));

  expect(alert.mock.calls[0][0]).toBe('¿Eliminar donación?');
  expect(api.deleteDonation).toHaveBeenCalledWith(1);
  await waitFor(() => expect(screen.queryByText('Donante 1')).not.toBeOnTheScreen());
});

test('a Manager deletes an expense and a goal with the web questions', async () => {
  accept();
  api.getExpensesPaged.mockResolvedValue(page([expense(4)], 1, 1, 25));
  api.getGoals.mockResolvedValue([goal(5)]);
  [api.deleteExpense, api.deleteGoal].forEach(mock => mock.mockResolvedValue(undefined));
  await openFunds('/funds?tab=expenses');

  await fireEvent.press(await screen.findByRole('button', { name: 'Eliminar Gasto 4' }));
  await fireEvent.press(segment('Objetivos'));
  await fireEvent.press(await screen.findByRole('button', { name: 'Eliminar Objetivo 5' }));

  expect(alert.mock.calls.map(call => call[0])).toEqual(['¿Eliminar gasto?', '¿Eliminar objetivo?']);
  expect(api.deleteExpense).toHaveBeenCalledWith(4);
  expect(api.deleteGoal).toHaveBeenCalledWith(5);
});

test('a volunteer cannot delete nor download', async () => {
  (authApi.me as jest.Mock).mockResolvedValue(volunteer);
  api.getDonationsPaged.mockResolvedValue(page([donation(1)], 1, 1, 25));

  await openFunds();
  await screen.findByText('Donante 1');

  expect(screen.queryByRole('button', { name: /^Eliminar/ })).not.toBeOnTheScreen();
  expect(screen.queryByRole('button', { name: 'Descargar CSV' })).not.toBeOnTheScreen();
});

test('a Manager downloads the CSV of donations and of expenses, not of goals', async () => {
  const open = jest.spyOn(Linking, 'openURL').mockResolvedValue(undefined);
  await openFunds();

  await fireEvent.press(screen.getByRole('button', { name: 'Descargar CSV' }));
  await fireEvent.press(segment('Gastos'));
  await fireEvent.press(screen.getByRole('button', { name: 'Descargar CSV' }));
  await fireEvent.press(segment('Objetivos'));

  expect(open.mock.calls).toEqual([['/api/export/donations'], ['/api/export/expenses']]);
  expect(screen.queryByRole('button', { name: 'Descargar CSV' })).not.toBeOnTheScreen();
});

test('a failed load shows the error', async () => {
  api.getDonationsPaged.mockRejectedValue(new Error('down'));

  await openFunds();

  expect(await screen.findByText('Error al cargar los datos.')).toBeOnTheScreen();
});
